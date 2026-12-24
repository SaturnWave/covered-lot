using CoveredLot.Core.Session;
using PuzzleCore;

namespace CoveredLot.Core.Stats
{
    /// <summary>
    /// The player's own record (Q101; docs/design-q198/STATES-Q228.md, 2.3): the levels they have passed, how the bays their
    /// wins had in use compare with par, and their days with the Daily Lot. Nothing is kept for it: it is counted from what
    /// the game keeps anyway, and a level an update has taken off the map stays in it (Q166).
    /// </summary>
    public sealed class PlayerStats
    {
        internal PlayerStats(LevelStars stars, Option<CoveredWins> covered, DailyStats daily)
        {
            WonAtPar = stars.CountOf(StarRating.Three);
            WonOneOver = stars.CountOf(StarRating.Two);
            WonWithMore = stars.CountOf(StarRating.One);
            Stars = stars.Total;
            Covered = covered;
            Daily = daily;
        }

        /// <summary>The levels won, in whichever order.</summary>
        public int LevelsPassed => WonAtPar + WonOneOver + WonWithMore;

        /// <summary>The levels whose best win had no more bays in use at once than their par: those with three stars.</summary>
        public int WonAtPar { get; }

        /// <summary>The levels whose best win had one bay more in use: those with two stars.</summary>
        public int WonOneOver { get; }

        /// <summary>The other levels won, with a single star.</summary>
        public int WonWithMore { get; }

        /// <summary>The stars of every level won, together.</summary>
        public int Stars { get; }

        /// <summary>The covered levels won; None before the first, and where nothing keeps the covers Insight lifted.</summary>
        public Option<CoveredWins> Covered { get; }

        public DailyStats Daily { get; }
    }
}
