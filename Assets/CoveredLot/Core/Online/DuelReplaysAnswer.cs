using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// GetDuel's answer as the phone reads it: a duel's two replays, which go only to the duel's two players and only once
    /// both attempts are in (docs/duel-server.md section 8). Closed set: the replays, or unknown when the duel is not over,
    /// is not the player's, or was deleted 30 days after it ended. Only <see cref="DuelAnswerJson"/> makes one.
    /// </summary>
    public abstract class DuelReplaysAnswer
    {
        private DuelReplaysAnswer()
        {
        }

        /// <summary>Both players' records, as the engine's RecordJson writes them; a side's is None when its attempt was not sent in time.</summary>
        public sealed class Replays : DuelReplaysAnswer
        {
            internal Replays(Option<string> mine, Option<string> theirs)
            {
                Mine = mine;
                Theirs = theirs;
            }

            public Option<string> Mine { get; }

            public Option<string> Theirs { get; }
        }

        /// <summary>No duel of the player's that is over has this id.</summary>
        public sealed class Unknown : DuelReplaysAnswer
        {
            internal Unknown()
            {
            }
        }
    }
}
