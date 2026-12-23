using CoveredLot.Core.Online;

namespace CoveredLot.Core.Leagues
{
    /// <summary>How the player stands in a league period, as far as the phone knows. Closed set.</summary>
    public abstract class LeagueStanding
    {
        private LeagueStanding()
        {
        }

        /// <summary>No Daily Lot of the period has counted for the player yet, so they are in no group of it.</summary>
        public sealed class NotStarted : LeagueStanding
        {
            internal NotStarted()
            {
            }
        }

        /// <summary>The player has played in the period, and the server is being asked for their table.</summary>
        public sealed class Asked : LeagueStanding
        {
            internal Asked()
            {
            }
        }

        /// <summary>The player has played in the period, and the server gave no answer when it was asked for their table.</summary>
        public sealed class NoAnswer : LeagueStanding
        {
            internal NoAnswer()
            {
            }
        }

        /// <summary>The player's group, as the server last gave it.</summary>
        public sealed class Ranked : LeagueStanding
        {
            internal Ranked(LeagueTable.Standings table) => Table = table;

            public LeagueTable.Standings Table { get; }

            /// <summary>The player's own row.</summary>
            public LeagueRow You
            {
                get
                {
                    foreach (LeagueRow row in Table.Rows)
                    {
                        if (row.IsYou)
                        {
                            return row;
                        }
                    }

                    throw new System.InvalidOperationException("A table has a row of the player's own: its reader makes sure.");
                }
            }
        }
    }
}
