using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The dates the Daily Lot prints. Every day of the calendar from 1970 to the end of 2199 has the year, the month, the day of the
    /// month and the weekday .NET's calendar gives it; its key on the wire names it and reads back to the same day; and a
    /// text that is no date, or is before 1970, names no day.
    /// </summary>
    public sealed class CalendarDateTests
    {
        /// <summary>The days from 1 January 1970 to 31 December 2199.</summary>
        private static readonly int DaysChecked = DateOnly.FromDateTime(new DateTime(2200, 1, 1)).DayNumber - Epoch.DayNumber;

        private static DateOnly Epoch => new(1970, 1, 1);

        [Fact]
        public void Every_day_has_the_date_and_the_weekday_of_the_calendar()
        {
            Assert.All(Enumerable.Range(0, DaysChecked), number =>
            {
                DateOnly expected = Epoch.AddDays(number);

                CalendarDate date = CalendarDate.Of(new UtcDay(number));

                int weekday = expected.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)expected.DayOfWeek;
                Assert.Equal(
                    (expected.Year, expected.Month, expected.Day, weekday),
                    (date.Year, (int)date.Month, date.DayOfMonth, (int)date.Weekday));
            });
        }

        [Fact]
        public void Every_day_s_key_names_its_date_and_reads_back_to_the_day()
        {
            Assert.All(Enumerable.Range(0, DaysChecked), number =>
            {
                var day = new UtcDay(number);

                string key = DailyLevel.KeyOf(day);

                Assert.Equal(Epoch.AddDays(number).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), key);
                Assert.Equal(Option.Some(day), DailyLevel.DayOf(key));
            });
        }

        [Theory]
        [InlineData("1969-12-31")]
        [InlineData("2026-02-29")]
        [InlineData("2100-02-29")]
        [InlineData("2026-13-01")]
        [InlineData("2026-00-10")]
        [InlineData("2026-04-31")]
        [InlineData("2026-12-00")]
        [InlineData("2026-12-1")]
        [InlineData("26-12-17")]
        [InlineData("2026/12/17")]
        [InlineData("")]
        public void A_text_that_is_no_date_or_is_before_1970_names_no_day(string key)
        {
            Assert.Equal(Option.None<UtcDay>(), DailyLevel.DayOf(key));
        }
    }
}
