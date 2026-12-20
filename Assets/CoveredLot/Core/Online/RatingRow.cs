using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// A row of the rating board (Q194): a player's generated name, their rating as it is shown, their place where one is
    /// known, and whether the row is the player's own.
    /// </summary>
    public sealed class RatingRow
    {
        internal RatingRow(LeagueName name, int rating, Option<LeaguePlace> place, bool isYou)
        {
            Name = name;
            Rating = rating;
            Place = place;
            IsYou = isYou;
        }

        public LeagueName Name { get; }

        /// <summary>The rating as it is shown: a whole number of points.</summary>
        public int Rating { get; }

        /// <summary>The place, which every row of the board's top has; None below the top, where nobody is counted.</summary>
        public Option<LeaguePlace> Place { get; }

        /// <summary>Whether the row is the player's own.</summary>
        public bool IsYou { get; }
    }
}
