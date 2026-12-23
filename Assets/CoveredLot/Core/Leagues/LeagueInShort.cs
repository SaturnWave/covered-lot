using CoveredLot.Core.Online;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// How a player who can play in the league stands in this week's, as the Daily Lot's page and home's ticket tell it in
    /// short. Closed set.
    /// </summary>
    public abstract class LeagueInShort
    {
        private LeagueInShort()
        {
        }

        /// <summary>The player has not been told how the league works yet, so it is new to them.</summary>
        public sealed class NotTold : LeagueInShort
        {
            internal NotTold()
            {
            }
        }

        /// <summary>The player is in, and the phone has no table of theirs this week.</summary>
        public sealed class NoPlaceYet : LeagueInShort
        {
            internal NoPlaceYet()
            {
            }
        }

        /// <summary>The player's place in their group this week, as the server last gave it.</summary>
        public sealed class Placed : LeagueInShort
        {
            internal Placed(LeaguePlace place, int size, LeaguePoints points)
            {
                Place = place;
                Size = size;
                Points = points;
            }

            public LeaguePlace Place { get; }

            /// <summary>How many players the group holds.</summary>
            public int Size { get; }

            public LeaguePoints Points { get; }
        }
    }
}
