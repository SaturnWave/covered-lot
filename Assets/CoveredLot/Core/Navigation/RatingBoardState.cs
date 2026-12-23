using CoveredLot.Core.Online;

namespace CoveredLot.Core.Navigation
{
    /// <summary>What the rating board's page has to show. The phone does not keep the board: each visit asks the server. Closed set.</summary>
    public abstract class RatingBoardState
    {
        private RatingBoardState()
        {
        }

        /// <summary>The server is being asked.</summary>
        public sealed class Asked : RatingBoardState
        {
            internal Asked()
            {
            }
        }

        /// <summary>No answer came.</summary>
        public sealed class NoAnswer : RatingBoardState
        {
            internal NoAnswer()
            {
            }
        }

        public sealed class Given : RatingBoardState
        {
            internal Given(RatingBoardAnswer answer) => Answer = answer;

            public RatingBoardAnswer Answer { get; }
        }
    }
}
