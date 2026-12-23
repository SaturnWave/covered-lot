using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A moment by the player's own clock (<see cref="LocalMoment"/>): its calendar day and its time of day follow the time
    /// zone the phone is set to, on both sides of Greenwich and of midnight.
    /// </summary>
    public sealed class LocalMomentTests
    {
        private const int Hour = 3600;

        /// <summary>2026-12-31 22:35:20 UTC, a Thursday.</summary>
        private static readonly UtcInstant LateOnTheLastDay = new(1_798_756_520);

        [Theory]
        [InlineData(0, 2026, Month.December, 31, Weekday.Thursday, 22, 35)]
        [InlineData(3 * Hour, 2027, Month.January, 1, Weekday.Friday, 1, 35)]
        [InlineData((5 * Hour) + 1800, 2027, Month.January, 1, Weekday.Friday, 4, 5)]
        [InlineData(-10 * Hour, 2026, Month.December, 31, Weekday.Thursday, 12, 35)]
        [InlineData(-23 * Hour, 2026, Month.December, 30, Weekday.Wednesday, 23, 35)]
        public void The_calendar_and_the_clock_follow_the_player_s_time_zone(
            int secondsAhead, int year, Month month, int dayOfMonth, Weekday weekday, int hour, int minute)
        {
            var moment = new LocalMoment(LateOnTheLastDay, secondsAhead);

            Assert.Equal((year, month, dayOfMonth, weekday), (moment.Date.Year, moment.Date.Month, moment.Date.DayOfMonth, moment.Date.Weekday));
            Assert.Equal((hour, minute), (moment.Hour, moment.Minute));
        }

        [Fact]
        public void A_phone_whose_clock_stands_at_the_calendar_s_first_moment_shows_no_day_before_it()
        {
            var moment = new LocalMoment(new UtcInstant(0), -5 * Hour);

            Assert.Equal((1970, Month.January, 1), (moment.Date.Year, moment.Date.Month, moment.Date.DayOfMonth));
            Assert.Equal((0, 0), (moment.Hour, moment.Minute));
        }
    }
}
