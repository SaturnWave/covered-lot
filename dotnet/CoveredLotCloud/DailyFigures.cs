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
    /// One day's shared figures, which "X% solved it unaided" and the histogram of peaks are made from: how many counted
    /// attempts were opened, how many ended won, failed and conceded, and how many wins reached each peak of bays in use.
    /// They are counts only, with no player id (Q116), kept in the Private custom item <see cref="CustomId"/> under the
    /// day's key (<see cref="DailyDay.Key"/>):
    /// <c>{"v":1,"opened":0,"won":0,"failed":0,"conceded":0,"peaks":{}}</c>, the peaks by their number of bays, each with
    /// its count of wins. tools/daily-pool.sh writes each day's figures at zero with its board, so that every later update
    /// can carry Cloud Save's write lock. Only a server writes the item, so a stored value of another shape, or with counts
    /// that do not add up, is a defect and does not read.
    /// </summary>
    public sealed class DailyFigures
    {
        /// <summary>The figures' Private custom item, one key per day. "test-" because only test players and bots play before the release (U30).</summary>
        public const string CustomId = "test-daily-figures";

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

        private DailyFigures(int opened, int won, int failed, int conceded, SortedDictionary<CapacityCount, int> winsByPeak)
        {
            Opened = opened;
            Won = won;
            Failed = failed;
            Conceded = conceded;
            _winsByPeak = winsByPeak;
        }

        /// <summary>A day no counted attempt was opened on yet.</summary>
        public static DailyFigures Zero { get; } = new(0, 0, 0, 0, new SortedDictionary<CapacityCount, int>());

        /// <summary>Counted attempts opened. Some of them are not finished yet, or never will be.</summary>
        public int Opened { get; }

        public int Won { get; }

        public int Failed { get; }

        public int Conceded { get; }

        /// <summary>The wins at each peak, in ascending order of the peak.</summary>
        public IReadOnlyDictionary<CapacityCount, int> WinsByPeak => _winsByPeak;

        /// <summary>These figures with one more counted attempt opened.</summary>
        public DailyFigures WithOneMoreOpened() => new(checked(Opened + 1), Won, Failed, Conceded, _winsByPeak);

        /// <summary>
        /// These figures with a counted attempt's result: its end counted, and a win at its peak. Throws when every opened
        /// attempt has ended already: the module counts a result only for an attempt the figures counted as opened.
        /// </summary>
        public DailyFigures With(DailyResult result)
        {
            if ((long)Won + Failed + Conceded >= Opened)
            {
                throw new InvalidOperationException("A result is counted only for an opened attempt, and every opened attempt has ended.");
            }

            return result.End switch
            {
                DailyEnd.Won => new DailyFigures(Opened, Won + 1, Failed, Conceded, WinsWithOneAt(result.Peak.Bays)),
                DailyEnd.Failed => new DailyFigures(Opened, Won, Failed + 1, Conceded, _winsByPeak),
                DailyEnd.Conceded => new DailyFigures(Opened, Won, Failed, Conceded + 1, _winsByPeak),
                _ => throw new ArgumentOutOfRangeException(nameof(result), result.End, "Not an end of a counted attempt."),
            };
        }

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
        /// Reads a stored value. Throws <see cref="FormatException"/> when it is not the figures' shape, or its counts do not
        /// add up: more attempts ended than were opened, or the wins at each peak do not add up to the wins.
        /// </summary>
        public static DailyFigures FromJson(JToken value)
        {
            if (!(value is JObject figures) || figures.Count != FieldCount || !(figures[PeaksField] is JObject peaks)
                || CountIn(figures, VersionField) != Version)
            {
                throw new FormatException("The day's figures are not an object of v 1, four counts and the peaks.");
            }

            int opened = CountIn(figures, OpenedField);
            int won = CountIn(figures, WonField);
            int failed = CountIn(figures, FailedField);
            int conceded = CountIn(figures, ConcededField);
            var winsByPeak = new SortedDictionary<CapacityCount, int>();
            foreach (JProperty peak in peaks.Properties())
            {
                int wins = CountIn(peaks, peak.Name);
                if (!IsCanonicalCount(peak.Name, out int bays) || wins == 0)
                {
                    throw new FormatException("The day's figures hold a peak that is not a number of bays with one win or more.");
                }

                winsByPeak.Add(new CapacityCount(bays), wins);
            }

            if ((long)won + failed + conceded > opened || winsByPeak.Values.Sum(count => (long)count) != won)
            {
                throw new FormatException("The day's figures do not add up.");
            }

            return new DailyFigures(opened, won, failed, conceded, winsByPeak);
        }

        /// <summary>The wins at each peak with one more win at the given peak. The figures never change a dictionary they hold.</summary>
        private SortedDictionary<CapacityCount, int> WinsWithOneAt(CapacityCount peak)
        {
            var wins = new SortedDictionary<CapacityCount, int>(_winsByPeak);
            wins[peak] = wins.TryGetValue(peak, out int count) ? checked(count + 1) : 1;
            return wins;
        }

        /// <summary>The named field's value as a count: an integer from 0 to int.MaxValue. Throws FormatException otherwise.</summary>
        private static int CountIn(JObject owner, string field) =>
            owner[field] is JValue { Type: JTokenType.Integer, Value: long count } && count >= 0 && count <= int.MaxValue
                ? (int)count
                : throw new FormatException("A count in the day's figures is not an integer from 0 up.");

        /// <summary>Whether the text is a count as the figures write it: decimal digits, no sign and no leading zero.</summary>
        private static bool IsCanonicalCount(string text, out int count) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count)
            && count.ToString(CultureInfo.InvariantCulture) == text;
    }
}
