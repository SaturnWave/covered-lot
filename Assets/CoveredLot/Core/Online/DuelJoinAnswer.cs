namespace CoveredLot.Core.Online
{
    /// <summary>
    /// JoinFriendDuel's answer as the phone reads it (Q196). Closed set: the player plays the friend's duel second, or the
    /// code gave them none, with the first of the module's checks it failed. Only <see cref="DuelAnswerJson"/> makes one, from
    /// Cloud Code's reply. A failed call is no answer: the phone sends the code again, and if the first sending took the duel
    /// after all, the next resumes the attempt it opened.
    /// </summary>
    public abstract class DuelJoinAnswer
    {
        private DuelJoinAnswer()
        {
        }

        /// <summary>The player plays this attempt, second. Opening the board counts it (docs/duel-server.md).</summary>
        public sealed class Playing : DuelJoinAnswer
        {
            internal Playing(DuelAttempt attempt) => Attempt = attempt;

            public DuelAttempt Attempt { get; }
        }

        /// <summary>The code gave the player no duel, and nothing changed.</summary>
        public sealed class Refused : DuelJoinAnswer
        {
            internal Refused(DuelJoinRefusal reason) => Reason = reason;

            public DuelJoinRefusal Reason { get; }
        }
    }
}
