namespace CoveredLot.Core.Online
{
    /// <summary>A row of a group's standings: a member's name, points and place (Q187), and whether the row is the player's own.</summary>
    public sealed class LeagueRow
    {
        internal LeagueRow(LeagueName name, LeaguePoints points, LeaguePlace place, bool isYou)
        {
            Name = name;
            Points = points;
            Place = place;
            IsYou = isYou;
        }

        public LeagueName Name { get; }

        public LeaguePoints Points { get; }

        public LeaguePlace Place { get; }

        /// <summary>Whether the row is the player's own; exactly one row of a table is.</summary>
        public bool IsYou { get; }
    }
}
