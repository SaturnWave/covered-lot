namespace CoveredLot.Core.Online
{
    /// <summary>
    /// StartDuel's and CreateFriendDuel's answer as the phone reads it (Q191, Q196). Closed set: the player plays a duel, which
    /// is the attempt they had open, a waiting result they took (StartDuel alone), or a new duel they play first; or they
    /// cannot start one now, since three of their results wait, or since the pool has no board left; StartDuel answers either
    /// only when no waiting result fits them. Only <see cref="DuelAnswerJson"/> makes one, from Cloud Code's reply.
    /// </summary>
    public abstract class DuelStartAnswer
    {
        private DuelStartAnswer()
        {
        }

        /// <summary>The player plays this attempt. Opening the board counts it (docs/duel-server.md).</summary>
        public sealed class Playing : DuelStartAnswer
        {
            internal Playing(DuelAttempt attempt) => Attempt = attempt;

            public DuelAttempt Attempt { get; }
        }

        /// <summary>Three of the player's results wait for opponents (Q193), and no waiting result fits a rated duel's start now.</summary>
        public sealed class Full : DuelStartAnswer
        {
            internal Full()
            {
            }
        }

        /// <summary>The pool has no board left for a new duel, and no waiting result fits a rated duel's start now.</summary>
        public sealed class NoBoard : DuelStartAnswer
        {
            internal NoBoard()
            {
            }
        }
    }
}
