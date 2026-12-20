using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// GetRatingBoard's answer as the phone reads it (Q194): the player's shown rating and whether it is still provisional,
    /// where they stand on the board, and the board's top. Only <see cref="RatingBoardJson"/> makes one, from Cloud Code's reply.
    /// </summary>
    public sealed class RatingBoardAnswer
    {
        internal RatingBoardAnswer(int rating, bool isProvisional, RatingBoardStanding standing, ReadOnlyArray<RatingRow> top)
        {
            Rating = rating;
            IsProvisional = isProvisional;
            Standing = standing;
            Top = top;
        }

        /// <summary>The player's rating as it is shown, on the board or not: a whole number of points.</summary>
        public int Rating { get; }

        /// <summary>Whether the rating is still provisional, which the phone shows with a "?" (Q194).</summary>
        public bool IsProvisional { get; }

        public RatingBoardStanding Standing { get; }

        /// <summary>The board's top, at most 100 rows from the highest rating down, each with its place; empty while nobody is on the board.</summary>
        public ReadOnlyArray<RatingRow> Top { get; }
    }
}
