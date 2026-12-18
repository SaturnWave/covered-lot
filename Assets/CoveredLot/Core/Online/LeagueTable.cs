using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A league table in GetLeague's answer, the week's or the month's: not started, before the player's first counted
    /// daily of the period, or the standings of the player's group. Closed set: only Core makes its cases, as only Core
    /// reads them.
    /// </summary>
    public abstract class LeagueTable
    {
        private LeagueTable()
        {
        }

        /// <summary>The player has no counted daily in the period yet, so they are in no group of it.</summary>
        public sealed class NotStarted : LeagueTable
        {
            internal NotStarted()
            {
            }
        }

        /// <summary>
        /// The standings of the player's group: the period's key, how many of its days are left, today's included, and
        /// one row for each member, from the most points down, the player's own marked.
        /// </summary>
        public sealed class Standings : LeagueTable
        {
            internal Standings(string period, int daysLeft, ReadOnlyArray<LeagueRow> rows)
            {
                Period = period;
                DaysLeft = daysLeft;
                Rows = rows;
            }

            /// <summary>The period's key: a week's Monday, yyyy-MM-dd, or a month, yyyy-MM.</summary>
            public string Period { get; }

            /// <summary>How many days of the period are left, today's included: 1 on its last day.</summary>
            public int DaysLeft { get; }

            public ReadOnlyArray<LeagueRow> Rows { get; }
        }
    }
}
