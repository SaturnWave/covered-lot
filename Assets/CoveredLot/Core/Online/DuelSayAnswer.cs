namespace CoveredLot.Core.Online
{
    /// <summary>
    /// SayLine's answer as the phone reads it (Q232, docs/duel-server.md). Closed set: the player's line to the opponent of the
    /// duel stands, or the duel is unknown: it is no duel that both have played, its opponent has left the game, or the player
    /// has blocked them. Only <see cref="DuelAnswerJson"/> makes one, from Cloud Code's reply.
    /// </summary>
    public abstract class DuelSayAnswer
    {
        private DuelSayAnswer()
        {
        }

        /// <summary>The player has said a line in the duel.</summary>
        public sealed class Said : DuelSayAnswer
        {
            internal Said(DuelLine line) => Line = line;

            /// <summary>The one that stands: the first they said there, which may be another than the call's when an answer before got lost.</summary>
            public DuelLine Line { get; }
        }

        /// <summary>The player has no opponent in this duel to say a line to.</summary>
        public sealed class Unknown : DuelSayAnswer
        {
            internal Unknown()
            {
            }
        }
    }
}
