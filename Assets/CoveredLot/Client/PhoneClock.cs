using System;
using CoveredLot.Core.Duels;
using SharedClient;

namespace CoveredLot.Client
{
    /// <summary>
    /// The phone's clock as a UTC moment, never before 1970: the play data's moments, and the Daily Lot's once the server's
    /// clock has corrected it (<see cref="CoveredLot.Core.Daily.CorrectedClock"/>); and the time zone the phone is set to.
    /// </summary>
    internal static class PhoneClock
    {
        public static UtcInstant Now() => new(Math.Max(0L, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

        /// <summary>The moment as the phone's own clock shows it, by the summer or the winter time of its zone at that moment.</summary>
        public static LocalMoment LocalOf(UtcInstant moment)
        {
            TimeSpan aheadOfUtc = TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.FromUnixTimeSeconds(moment.UnixSeconds));

            return new LocalMoment(moment, (int)aheadOfUtc.TotalSeconds);
        }
    }
}
