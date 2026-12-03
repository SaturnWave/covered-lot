using PuzzleCore.Records;

namespace CoveredLot.Core.Session
{
    /// <summary>
    /// The play clock the Client gives Core, which reads no clock itself (P12 item 8): the play time so far, in milliseconds.
    /// It never goes back, and it stands still while the game is not in front, so the times an attempt's record keeps are
    /// the player's own.
    /// </summary>
    public interface IPlayClock
    {
        ElapsedMs Elapsed { get; }
    }

    /// <summary>A play clock that never moves: each action on it comes 0 ms after the one before (the par-path replay; tests).</summary>
    public sealed class StoppedClock : IPlayClock
    {
        private StoppedClock()
        {
        }

        public static StoppedClock Instance { get; } = new StoppedClock();

        public ElapsedMs Elapsed => new ElapsedMs(0);
    }
}
