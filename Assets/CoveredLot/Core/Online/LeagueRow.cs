using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A row of a group's standings: a member's badge, the tag they won in the period before, their points and place (Q187),
    /// and whether the row is the player's own.
    /// </summary>
    public sealed class LeagueRow
    {
        internal LeagueRow(PlayerBadge badge, Option<LeagueBand> tag, LeaguePoints points, LeaguePlace place, bool isYou)
        {
            Badge = badge;
            Tag = tag;
            Points = points;
            Place = place;
            IsYou = isYou;
        }

        public PlayerBadge Badge { get; }

        /// <summary>
        /// The band of the member's place in the period just before, whose tag stands beside their name through this one (Q186,
        /// Q199); None when they had no place there, or before that period has closed.
        /// </summary>
        public Option<LeagueBand> Tag { get; }

        public LeaguePoints Points { get; }

        public LeaguePlace Place { get; }

        /// <summary>Whether the row is the player's own; exactly one row of a table is.</summary>
        public bool IsYou { get; }
    }
}
