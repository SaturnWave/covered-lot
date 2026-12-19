namespace CoveredLot.Core.Online
{
    /// <summary>
    /// BlockOpponent's answer as the phone reads it (docs/duel-server.md section 8). Closed set: the duel's opponent is
    /// blocked, so the two are never paired again, or the duel is unknown: it is not the player's, it has no opponent yet,
    /// or it was deleted 30 days after it ended. Only <see cref="DuelAnswerJson"/> makes one, from Cloud Code's reply.
    /// </summary>
    public abstract class DuelBlockAnswer
    {
        private DuelBlockAnswer()
        {
        }

        /// <summary>The opponent is blocked, which a second call keeps as it is.</summary>
        public sealed class Blocked : DuelBlockAnswer
        {
            internal Blocked()
            {
            }
        }

        /// <summary>No duel of the player's with an opponent has this id.</summary>
        public sealed class Unknown : DuelBlockAnswer
        {
            internal Unknown()
            {
            }
        }
    }
}
