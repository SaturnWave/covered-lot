using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// SubmitDuel's answer as the phone reads it. Closed set: the first player's result counted and waits for an opponent;
    /// the second player's result counted and ended the duel, with the result and the first player's replay; or the record
    /// was refused, with the first check it failed. Only <see cref="DuelAnswerJson"/> makes one, from Cloud Code's reply. A
    /// failed call is no answer: the phone keeps the record and sends it again, and if the first sending counted after all,
    /// the module refuses the next as already sent and GetDuels gives the result.
    /// </summary>
    public abstract class DuelRecordAnswer
    {
        private DuelRecordAnswer()
        {
        }

        /// <summary>The player played first: their result counts and waits for an opponent.</summary>
        public sealed class Waiting : DuelRecordAnswer
        {
            internal Waiting(DuelWaiting result) => Result = result;

            public DuelWaiting Result { get; }
        }

        /// <summary>The player played second: the duel is over, and the first player's replay comes with the result.</summary>
        public sealed class Ended : DuelRecordAnswer
        {
            internal Ended(DuelResult.Played result, Option<string> theirReplay)
            {
                Result = result;
                TheirReplay = theirReplay;
            }

            public DuelResult.Played Result { get; }

            /// <summary>The first player's record, as the engine's RecordJson writes it; None when they did not send their attempt in time.</summary>
            public Option<string> TheirReplay { get; }
        }

        /// <summary>The record changed nothing: the first of the module's checks it failed.</summary>
        public sealed class Refused : DuelRecordAnswer
        {
            internal Refused(DuelRefusal reason) => Reason = reason;

            public DuelRefusal Reason { get; }
        }
    }
}
