using PuzzleCore;
using PuzzleCore.Play;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// What the fail screen is decided from (P12 item 5, shared §2): whether one more bay could still win (the near miss),
    /// whether some rewind the fence allows could (the rewind reach), and the longest rewind the attempt allows at that
    /// fail, which the picker offers and its line names ("up to N moves", Q129). The engine's two solves give the first
    /// two; the fail cause, the third solve, waits until the screen has answered (TC9, P9).
    /// </summary>
    public sealed class OfferFacts
    {
        public OfferFacts(NearMiss nearMiss, RewindReach rewindReach, MoveCount rewindLimit)
        {
            NearMiss = nearMiss;
            RewindReach = rewindReach;
            RewindLimit = rewindLimit;
        }

        public NearMiss NearMiss { get; }

        public RewindReach RewindReach { get; }

        /// <summary>The longest rewind the attempt allows at the fail: 0 to 5 moves.</summary>
        public MoveCount RewindLimit { get; }
    }
}
