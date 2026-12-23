using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// The player's result in a closed league period, as the page that shows it once needs it: the result, the period, its
    /// days, and whether its tag stands beside the player's name now.
    /// </summary>
    public sealed class ClosedPeriod
    {
        internal ClosedPeriod(LeagueResult result, LeagueSpan span, ReadOnlyArray<DailyRowDay> days, bool isTheLast)
        {
            Result = result;
            Span = span;
            Days = days;
            IsTheLast = isTheLast;
        }

        public LeagueResult Result { get; }

        public LeagueSpan Span { get; }

        /// <summary>The period's days, from its first, as the phone knows them.</summary>
        public ReadOnlyArray<DailyRowDay> Days { get; }

        /// <summary>
        /// Whether it is the period just before the present one, whose tag stands beside the player's name through this one.
        /// A player who has been away is shown an older one.
        /// </summary>
        public bool IsTheLast { get; }
    }
}
