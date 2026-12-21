using System;
using SharedClient;

namespace CoveredLot.Client
{
    /// <summary>
    /// The phone's clock as a UTC moment, never before 1970: the play data's moments, and the Daily Lot's once the server's
    /// clock has corrected it (<see cref="CoveredLot.Core.Daily.CorrectedClock"/>).
    /// </summary>
    internal static class PhoneClock
    {
        public static UtcInstant Now() => new(Math.Max(0L, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
    }
}
