using CoveredLot.Core.Session;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// SubmitWin's answer as the phone reads it (Q171). Closed set: the record accepted, with what the win earned, or
    /// refused, with the first check it failed. Only <see cref="WinAnswerJson"/> makes one, from Cloud Code's reply.
    /// </summary>
    public abstract class WinAnswer
    {
        private WinAnswer()
        {
        }

        /// <summary>
        /// The win counts: its level, the attempt's stars, the level's best stars after the win, and the total of the
        /// player's best stars over the levels the server has judged, which is the test board's score.
        /// </summary>
        public sealed class Accepted : WinAnswer
        {
            internal Accepted(LevelId level, StarRating stars, StarRating levelBest, int totalStars)
            {
                Level = level;
                Stars = stars;
                LevelBest = levelBest;
                TotalStars = totalStars;
            }

            public LevelId Level { get; }

            public StarRating Stars { get; }

            public StarRating LevelBest { get; }

            public int TotalStars { get; }
        }

        /// <summary>The record changed nothing: the first of the module's checks it failed.</summary>
        public sealed class Refused : WinAnswer
        {
            internal Refused(Refusal reason) => Reason = reason;

            public Refusal Reason { get; }
        }
    }
}
