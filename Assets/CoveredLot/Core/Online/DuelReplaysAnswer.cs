using CoveredLot.Core.Catalogue;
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

        /// <summary>
        /// The board both had, and both players' records, as the engine's RecordJson writes them; a side's is None when its
        /// attempt was not sent in time, or the opponent has deleted their data.
        /// </summary>
        public sealed class Replays : DuelReplaysAnswer
        {
            internal Replays(string text, PeakPar par, Option<string> mine, Option<string> theirs)
            {
                Text = text;
                Par = par;
                Mine = mine;
                Theirs = theirs;
            }

            /// <summary>The board's level text.</summary>
            public string Text { get; }

            public PeakPar Par { get; }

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
