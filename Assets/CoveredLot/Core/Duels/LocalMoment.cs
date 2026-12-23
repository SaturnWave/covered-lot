using System;
using CoveredLot.Core.Daily;
using SharedClient;

namespace CoveredLot.Core.Duels
{
    /// <summary>A moment as the player's own clock and calendar show it, in the time zone their phone is set to.</summary>
    public readonly struct LocalMoment
    {
        private const int SecondsPerMinute = 60;
        private const int MinutesPerHour = 60;
        private const int HoursPerDay = 24;

        /// <summary>The moment at which the clock in UTC reads what the player's own reads at this one: the calendar and the time are counted from it.</summary>
        private readonly UtcInstant _readsInUtc;

        /// <param name="moment">The moment.</param>
        /// <param name="secondsAheadOfUtc">How far the player's clock is ahead of UTC at that moment; below zero west of Greenwich.</param>
        public LocalMoment(UtcInstant moment, int secondsAheadOfUtc) =>
            _readsInUtc = new UtcInstant(Math.Max(0, moment.UnixSeconds + secondsAheadOfUtc));

        public CalendarDate Date => CalendarDate.Of(_readsInUtc.Day);

        /// <summary>The hour, from 0 to 23.</summary>
        public int Hour => (int)(_readsInUtc.UnixSeconds / (SecondsPerMinute * MinutesPerHour) % HoursPerDay);

        /// <summary>The minute of the hour, from 0 to 59.</summary>
        public int Minute => (int)(_readsInUtc.UnixSeconds / SecondsPerMinute % MinutesPerHour);

        /// <summary>How many midnights the player's calendar has passed from its first day to this moment.</summary>
        internal long DayNumber => _readsInUtc.Day.Number;
    }

    /// <summary>A moment near the present, as a player would tell it: its day by how far it is from today, and its time.</summary>
    public sealed class NearMoment
    {
        internal NearMoment(LocalMoment moment, LocalMoment now)
        {
            Moment = moment;
            DaysFromToday = moment.DayNumber - now.DayNumber;
        }

        public LocalMoment Moment { get; }

        /// <summary>0 for a moment of today, 1 for tomorrow's, -1 for yesterday's.</summary>
        public long DaysFromToday { get; }
    }
}
