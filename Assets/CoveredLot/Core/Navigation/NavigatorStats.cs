using CoveredLot.Core.Daily;
using CoveredLot.Core.Stats;
using PuzzleCore;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's part of the player's stats (Q101): their page asks for them as it opens, and they are counted then, from
    /// the stars, the covers Insight lifted and the days of the Daily Lot.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>
        /// The player's stats, from the first level they win on: a plate in SETTINGS leads to them. They come with the Daily
        /// Lot, of which they say when it opens and then its days: a tester has none, nor has a game made without it.
        /// </summary>
        public Option<PlayerStats> Stats =>
            HasMoreThanLevels && _daily.HasValue && _stars.HighestWon.HasValue
                ? Option.Some(new PlayerStats(_stars, CoveredLevelsWon(), DailyStatsNow()))
                : Option.None<PlayerStats>();

        private DailyStats DailyStatsNow()
        {
            if (!OpenDaily.TryGet(out DailyDesk? desk))
            {
                return new DailyStats.NotOpen(DailyOpensAt);
            }

            DailyCounts counts = desk.Counts;

            return counts.Solved > 0 ? new DailyStats.Totals(counts) : new DailyStats.NoneSolved();
        }
    }
}
