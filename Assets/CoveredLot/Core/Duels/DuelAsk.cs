using CoveredLot.Core.Online;

namespace CoveredLot.Core.Duels
{
    /// <summary>What came of asking the server for a duel to play. Closed set.</summary>
    public abstract class DuelAsk
    {
        private DuelAsk()
        {
        }

        /// <summary>A duel is here with the player's try open, new or the one they had: <see cref="DuelDesk.Begin"/> plays it.</summary>
        public sealed class Open : DuelAsk
        {
            internal Open()
            {
            }
        }

        /// <summary>Three of the player's results wait for a rival (Q193), and no rival's result is there to take.</summary>
        public sealed class Full : DuelAsk
        {
            internal Full()
            {
            }
        }

        /// <summary>The game has no lot left for a new duel, or gave one that this version of the game cannot play.</summary>
        public sealed class NoLot : DuelAsk
        {
            internal NoLot()
            {
            }
        }

        /// <summary>The friend's code opened no duel, for this reason.</summary>
        public sealed class CodeRefused : DuelAsk
        {
            internal CodeRefused(DuelJoinRefusal reason) => Reason = reason;

            public DuelJoinRefusal Reason { get; }
        }

        /// <summary>No answer came: the phone is offline, or a service failed.</summary>
        public sealed class NoAnswer : DuelAsk
        {
            internal NoAnswer()
            {
            }
        }
    }
}
