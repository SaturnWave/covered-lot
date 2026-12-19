namespace CoveredLot.Core.Online
{
    /// <summary>
    /// StartDuel's answer as the phone reads it (Q191). Closed set: the player plays a duel, which is the attempt they had
    /// open, a waiting result they took, or a new duel they play first; or they cannot start one now, since three of their
    /// results wait and no waiting result fits them, or since no result fits them and the pool has no board left. Only
    /// <see cref="DuelAnswerJson"/> makes one, from Cloud Code's reply.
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

        /// <summary>Three of the player's results wait for opponents, and no waiting result fits them now (Q193).</summary>
        public sealed class Full : DuelStartAnswer
        {
            internal Full()
            {
            }
        }

        /// <summary>No waiting result fits the player now, and the pool has no board left for a new duel.</summary>
        public sealed class NoBoard : DuelStartAnswer
        {
            internal NoBoard()
            {
            }
        }
    }
}
