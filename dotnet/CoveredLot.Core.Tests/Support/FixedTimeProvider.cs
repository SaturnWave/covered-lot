using System;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>A clock of the server's kind that always reads the same instant, as the test gives it.</summary>
    internal sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now) => _now = now;

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
