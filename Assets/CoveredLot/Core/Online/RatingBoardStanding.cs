using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Where the player stands on the rating board (Q194). Closed set: only Core makes its cases, as only Core reads them. Only
    /// players whose rating is settled and who finished a rated duel in the last 7 days are on the board.
    /// </summary>
    public abstract class RatingBoardStanding
    {
        private RatingBoardStanding()
        {
        }

        /// <summary>The player is in the board's top, where their own row is marked.</summary>
        public sealed class InTop : RatingBoardStanding
        {
            internal InTop()
            {
            }
        }

        /// <summary>The player is on the board, below its top: their own row, with the players just above and just below it.</summary>
        public sealed class Below : RatingBoardStanding
        {
            internal Below(ReadOnlyArray<RatingRow> around) => Around = around;

            /// <summary>
            /// The rows around the player's own, marked, from the highest rating down: at most 5 with a higher rating, then
            /// the player's, then at most 5 with the same rating or a lower one.
            /// </summary>
            public ReadOnlyArray<RatingRow> Around { get; }
        }

        /// <summary>The player is not on the board: their rating is not settled yet, or no longer is after a long time away.</summary>
        public sealed class Unsettled : RatingBoardStanding
        {
            internal Unsettled()
            {
            }
        }

        /// <summary>The player is not on the board: their rating had settled, but their last rated duel ended more than 7 days ago.</summary>
        public sealed class Inactive : RatingBoardStanding
        {
            internal Inactive()
            {
            }
        }
    }
}
