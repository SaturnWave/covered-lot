using PuzzleCore.Play;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// The engine's fail analysis of a failed attempt as development builds' debug overlay shows it (P12 item 10): the near
    /// miss, the rewind reach and the fail cause, worked out by the steps and budgets of the game's own analysis
    /// (<see cref="FailedAttempt.Read"/>), each with what its solves cost.
    /// </summary>
    public sealed class FailReading
    {
        public FailReading(CostedAnswer<NearMiss> nearMiss, CostedAnswer<RewindReach> rewindReach, CostedAnswer<FailCause> cause)
        {
            NearMiss = nearMiss;
            RewindReach = rewindReach;
            Cause = cause;
        }

        public CostedAnswer<NearMiss> NearMiss { get; }

        public CostedAnswer<RewindReach> RewindReach { get; }

        public CostedAnswer<FailCause> Cause { get; }
    }
}
