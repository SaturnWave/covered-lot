using CoveredLot.Core.Session;
using PuzzleCore.Records;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>A play clock the test sets by hand.</summary>
    internal sealed class ManualClock : IPlayClock
    {
        public ManualClock(long ms) => Ms = ms;

        public long Ms { get; set; }

        public ElapsedMs Elapsed => new ElapsedMs(Ms);
    }
}
