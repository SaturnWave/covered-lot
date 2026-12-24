namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// The player's totals of the Daily Lot on a day (Q103), counted from their days (<see cref="DailyDays.CountsOn"/>). The
    /// days solved and the best run only ever grow; the running count starts again after a longer gap.
    /// </summary>
    public sealed class DailyCounts
    {
        internal DailyCounts(int solved, int onTheFirstTry, int running, int best)
        {
            Solved = solved;
            OnTheFirstTry = onTheFirstTry;
            Running = running;
            Best = best;
        }

        /// <summary>The days whose lot the player has solved, on any try.</summary>
        public int Solved { get; }

        /// <summary>Those of them that the day's first try solved.</summary>
        public int OnTheFirstTry { get; }

        /// <summary>
        /// The days solved in a row up to this day: one missed day in any seven is forgiven, and not counted. The day itself
        /// is not missed while it lasts.
        /// </summary>
        public int Running { get; }

        /// <summary>The longest run the player has had.</summary>
        public int Best { get; }
    }
}
