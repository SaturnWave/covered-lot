using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// The gold of a day's lot (Q227): so much for each star of the day's best try, whether it was the first or a later one.
    /// A try that earns more stars than those before it pays what they add, so that no day pays more than
    /// <see cref="ADay"/>.
    /// </summary>
    public static class DailyGold
    {
        public static Gold AStar { get; } = new(10);

        /// <summary>What three stars pay: the most a day pays.</summary>
        public static Gold ADay { get; } = Of(StarRating.Three);

        /// <summary>What a day pays in all when its best try has ended so: nothing unless it solved the lot.</summary>
        public static Gold Of(DailyResult best) => best.Stars.TryGet(out StarRating stars) ? Of(stars) : new Gold(0);

        /// <summary>
        /// The least a day with this mark has paid: a star for each league point of its first try, and one for a lot that a
        /// later try solved. The mark does not tell what later tries added.
        /// </summary>
        internal static Gold AtLeast(DailyMark mark)
        {
            int points = DailyMarks.PointsOf(mark).TryGet(out LeaguePoints earned) ? earned.Value : 0;
            return new Gold(AStar.Value * (points == 0 && DailyMarks.IsSolved(mark) ? 1 : points));
        }

        private static Gold Of(StarRating stars) => new(AStar.Value * (int)stars);
    }
}
