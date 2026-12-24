using CoveredLot.Core.Online;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// How far the player is, on the page of a duel's result, with saying a ready-made line to its opponent (Q232). The line that
    /// has been said, the result itself tells (<see cref="DuelTalk.Said"/>). Closed set.
    /// </summary>
    public abstract class LineStep
    {
        private LineStep()
        {
        }

        /// <summary>A slip offers them the lines.</summary>
        public sealed class Choosing : LineStep
        {
            internal Choosing()
            {
            }
        }

        /// <summary>The server is being told the one they have chosen.</summary>
        public sealed class Sending : LineStep
        {
            internal Sending(DuelLine line) => Line = line;

            public DuelLine Line { get; }
        }

        /// <summary>No answer came: as far as the phone knows, the opponent has no line of theirs.</summary>
        public sealed class NoConnection : LineStep
        {
            internal NoConnection(DuelLine line) => Line = line;

            public DuelLine Line { get; }
        }
    }
}
