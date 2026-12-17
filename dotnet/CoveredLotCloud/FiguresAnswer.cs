using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A day's figures in the module's answers (<see cref="DailyAnswerJson"/>): the counts, and the wins at each peak, by its
    /// number of bays in ascending order: <c>{"opened":3,"won":1,"failed":1,"conceded":0,"peaks":{"5":1}}</c>.
    /// </summary>
    public sealed class FiguresAnswer
    {
        private FiguresAnswer(int opened, int won, int failed, int conceded, IReadOnlyDictionary<string, int> peaks)
        {
            Opened = opened;
            Won = won;
            Failed = failed;
            Conceded = conceded;
            Peaks = peaks;
        }

        [JsonProperty(DailyAnswerJson.OpenedMember)]
        public int Opened { get; }

        [JsonProperty(DailyAnswerJson.WonMember)]
        public int Won { get; }

        [JsonProperty(DailyAnswerJson.FailedMember)]
        public int Failed { get; }

        [JsonProperty(DailyAnswerJson.ConcededMember)]
        public int Conceded { get; }

        [JsonProperty(DailyAnswerJson.PeaksMember)]
        public IReadOnlyDictionary<string, int> Peaks { get; }

        /// <summary>The figures' answer. The peaks keep the figures' order, ascending bays, which a dictionary does not promise to keep.</summary>
        public static FiguresAnswer Of(DailyFigures figures)
        {
            var peaks = new OrderedDictionary<string, int>();
            foreach (KeyValuePair<CapacityCount, int> peak in figures.WinsByPeak)
            {
                peaks.Add(peak.Key.Value.ToString(CultureInfo.InvariantCulture), peak.Value);
            }

            return new FiguresAnswer(figures.Opened, figures.Won, figures.Failed, figures.Conceded, peaks);
        }
    }
}
