using PuzzleCore.Play;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// The engine's fail analysis of a failed attempt as development builds' debug overlay shows it (P12 item 10): the near
    /// miss and the rewind reach the fail screen is decided from, and the fail cause the log keeps, worked out as the game
    /// works them out (<see cref="FailedAttempt.Read"/>), each with what its solves cost.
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
