using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Rules;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// What the engine's fail analysis finds for a failed attempt (P12 item 8; shared-design.md §5's fail_detail and §2's
    /// fail cause): whether one more bay could still win (the near miss), whether the longest rewind the fence allows
    /// could, up to five moves and none when the last move lifted a cover (the rewind reach), how the level was lost, why,
    /// and the share of its vehicles out.
    /// </summary>
    public sealed class FailFacts
    {
        public FailFacts(NearMiss nearMiss, RewindReach rewindReach, FailKind kind, FailCause cause, PerMille cleared)
        {
            NearMiss = nearMiss;
            RewindReach = rewindReach;
            Kind = kind;
            Cause = cause;
            Cleared = cleared;
        }

        public NearMiss NearMiss { get; }

        public RewindReach RewindReach { get; }

        public FailKind Kind { get; }

        public FailCause Cause { get; }

        /// <summary>The vehicles out, per mille of the level's, rounded down.</summary>
        public PerMille Cleared { get; }
    }
}
