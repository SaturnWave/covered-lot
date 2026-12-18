using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// GetLeague's answer as the phone reads it (<see cref="LeagueAnswerJson.ReadLeague"/>, docs/league-server.md): the
    /// week's table, the month's when the call asked for it (Q189), and the results of closed periods that the player was
    /// not shown before, oldest first.
    /// </summary>
    public sealed class LeagueAnswer
    {
        internal LeagueAnswer(LeagueTable week, Option<LeagueTable> month, ReadOnlyArray<LeagueResult> results)
        {
            Week = week;
            Month = month;
            Results = results;
        }

        public LeagueTable Week { get; }

        /// <summary>The month's table; None when the call did not ask for it.</summary>
        public Option<LeagueTable> Month { get; }

        /// <summary>The closed periods' results not shown before, oldest first; empty when there is none.</summary>
        public ReadOnlyArray<LeagueResult> Results { get; }
    }
}
