using System;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>A clock of the server's kind that reads the instant the test set, and moves on only when the test moves it.</summary>
    internal sealed class MovingTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public MovingTimeProvider(DateTimeOffset now) => _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan time) => _now += time;
    }
}
