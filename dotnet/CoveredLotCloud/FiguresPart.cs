using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// One of the parts a day's shared figures are kept in (Q185, <see cref="FiguresParts"/>): counts only, with no player
    /// id (Q116). A call adds its opened attempt, or its result, to one part, so that the day's players seldom write the same
    /// stored value at once; the day's figures are the parts added up (<see cref="DailyFigures.Of"/>). A part is stored as
    /// <c>{"v":1,"opened":0,"won":0,"failed":0,"conceded":0,"peaks":{}}</c>, the peaks by their number of bays, each with
    /// its count of wins. An attempt's opening and its result may go to different parts, so a part may hold more results
    /// than opened attempts; its wins at each peak still add up to its wins. Only a server writes a part, so a stored value
    /// of another shape is a defect and does not read.
    /// </summary>
    public sealed class FiguresPart
    {
        private const int Version = 1;
        private const string VersionField = "v";
        private const string OpenedField = "opened";
        private const string WonField = "won";
        private const string FailedField = "failed";
        private const string ConcededField = "conceded";
        private const string PeaksField = "peaks";
        private const int FieldCount = 6;

        /// <summary>The wins at each peak, in ascending order of the peak; a peak no win reached has no entry.</summary>
        private readonly SortedDictionary<CapacityCount, int> _winsByPeak;

        private FiguresPart(int opened, int won, int failed, int conceded, SortedDictionary<CapacityCount, int> winsByPeak)
        {
            Opened = opened;
            Won = won;
            Failed = failed;
            Conceded = conceded;
            _winsByPeak = winsByPeak;
        }

        /// <summary>A part no call has added to yet, as the pool's tool writes each part.</summary>
        public static FiguresPart Zero { get; } = new(0, 0, 0, 0, new SortedDictionary<CapacityCount, int>());

        /// <summary>Counted attempts opened. Some of them are not finished yet, or never will be.</summary>
        public int Opened { get; }

        public int Won { get; }

        public int Failed { get; }

        public int Conceded { get; }

        /// <summary>The wins at each peak, in ascending order of the peak.</summary>
        public IReadOnlyDictionary<CapacityCount, int> WinsByPeak => _winsByPeak;

        /// <summary>This part with one more counted attempt opened.</summary>
        public FiguresPart WithOneMoreOpened() => new(Opened + 1, Won, Failed, Conceded, _winsByPeak);

        /// <summary>
        /// This part with a counted attempt's result: its end counted, and a win at its peak. Whether the attempt was opened is
        /// for the day's figures to say, not the part (<see cref="FiguresParts.CountingIn"/>).
        /// </summary>
        public FiguresPart With(DailyResult result) =>
            result.End switch
            {
                DailyEnd.Won => new FiguresPart(Opened, Won + 1, Failed, Conceded, WinsWithOneAt(result.Peak.Bays)),
                DailyEnd.Failed => new FiguresPart(Opened, Won, Failed + 1, Conceded, _winsByPeak),
                DailyEnd.Conceded => new FiguresPart(Opened, Won, Failed, Conceded + 1, _winsByPeak),
                _ => throw new ArgumentOutOfRangeException(nameof(result), result.End, "Not an end of a counted attempt."),
            };

        public JObject ToJson()
        {
            var peaks = new JObject();
            foreach (KeyValuePair<CapacityCount, int> peak in _winsByPeak)
            {
                peaks.Add(peak.Key.Value.ToString(CultureInfo.InvariantCulture), peak.Value);
            }

            return new JObject
            {
                [VersionField] = Version,
                [OpenedField] = Opened,
                [WonField] = Won,
                [FailedField] = Failed,
                [ConcededField] = Conceded,
                [PeaksField] = peaks,
            };
        }

        /// <summary>
        /// Reads a stored part. Throws <see cref="FormatException"/> when it is not a part's shape, or its wins at each peak do
        /// not add up to its wins.
        /// </summary>
        public static FiguresPart FromJson(JToken value)
        {
            if (!(value is JObject part) || part.Count != FieldCount || !(part[PeaksField] is JObject peaks) || CountIn(part, VersionField) != Version)
            {
                throw new FormatException("A part of the day's figures is not an object of v 1, four counts and the peaks.");
            }

            int opened = CountIn(part, OpenedField);
            int won = CountIn(part, WonField);
            int failed = CountIn(part, FailedField);
            int conceded = CountIn(part, ConcededField);
            var winsByPeak = new SortedDictionary<CapacityCount, int>();
            foreach (JProperty peak in peaks.Properties())
            {
                int wins = CountIn(peaks, peak.Name);
                if (!IsCanonicalCount(peak.Name, out int bays) || wins == 0)
                {
                    throw new FormatException("A part of the day's figures holds a peak that is not a number of bays with one win or more.");
                }

                winsByPeak.Add(new CapacityCount(bays), wins);
            }

            if (winsByPeak.Values.Sum(count => (long)count) != won)
            {
                throw new FormatException("The wins at the peaks of a part of the day's figures do not add up to its wins.");
            }

            return new FiguresPart(opened, won, failed, conceded, winsByPeak);
        }

        /// <summary>The wins at each peak with one more win at the given peak. A part never changes a dictionary it holds.</summary>
        private SortedDictionary<CapacityCount, int> WinsWithOneAt(CapacityCount peak)
        {
            var wins = new SortedDictionary<CapacityCount, int>(_winsByPeak);
            wins[peak] = wins.TryGetValue(peak, out int count) ? count + 1 : 1;
            return wins;
        }

        /// <summary>The named field's value as a count: an integer from 0 to int.MaxValue. Throws FormatException otherwise.</summary>
        private static int CountIn(JObject owner, string field) =>
            owner[field] is JValue { Type: JTokenType.Integer, Value: long count } && count >= 0 && count <= int.MaxValue
                ? (int)count
                : throw new FormatException("A count in a part of the day's figures is not an integer from 0 up.");

        /// <summary>Whether the text is a count as a part writes it: decimal digits, no sign and no leading zero.</summary>
        private static bool IsCanonicalCount(string text, out int count) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count)
            && count.ToString(CultureInfo.InvariantCulture) == text;
    }
}
