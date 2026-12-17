using System.Collections.Generic;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A day's shared figures as the module's answers carry them (Q101, Q116): how many counted attempts were opened, how
    /// many ended won, failed and conceded, and the wins at each peak. Counts only, with no player id. "X% solved it unaided"
    /// and the histogram of peaks are made from them; which share the result screen shows is the design's call. Only
    /// <see cref="DailyAnswerJson"/> makes one, from an answer whose counts add up.
    /// </summary>
    public sealed class DailyTally
    {
        internal DailyTally(int opened, int won, int failed, int conceded, IReadOnlyDictionary<CapacityCount, int> winsByPeak)
        {
            Opened = opened;
            Won = won;
            Failed = failed;
            Conceded = conceded;
            WinsByPeak = winsByPeak;
        }

        /// <summary>
        /// Counted attempts opened. Some are not finished yet, or never will be, and two calls of one player opening their
        /// attempt at the same moment may count it twice; never fewer than the attempts that ended.
        /// </summary>
        public int Opened { get; }

        public int Won { get; }

        public int Failed { get; }

        public int Conceded { get; }

        /// <summary>The wins at each peak of bays in use, in ascending order of the peak; a peak no win reached has no entry.</summary>
        public IReadOnlyDictionary<CapacityCount, int> WinsByPeak { get; }
    }
}
