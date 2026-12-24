using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;

namespace CoveredLot.Core.Stats
{
    /// <summary>How the player stands with the Daily Lot, for their stats (Q101, Q103). Closed set.</summary>
    public abstract class DailyStats
    {
        private DailyStats()
        {
        }

        /// <summary>It has not opened to the player yet.</summary>
        public sealed class NotOpen : DailyStats
        {
            internal NotOpen(LevelNumber opensAt) => OpensAt = opensAt;

            /// <summary>The level whose win opens it.</summary>
            public LevelNumber OpensAt { get; }
        }

        /// <summary>It is open, and the player has solved no day's lot yet.</summary>
        public sealed class NoneSolved : DailyStats
        {
            internal NoneSolved()
            {
            }
        }

        /// <summary>What their days have come to.</summary>
        public sealed class Totals : DailyStats
        {
            internal Totals(DailyCounts counts) => Counts = counts;

            public DailyCounts Counts { get; }
        }
    }
}
