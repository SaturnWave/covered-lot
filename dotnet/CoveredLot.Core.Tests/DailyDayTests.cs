using System;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The Daily Lot's day (Q182): a calendar day in UTC, keyed "yyyy-MM-dd" in every culture, and its month "yyyy-MM"
    /// (Q185); today is the UTC day of the clock's reading, whatever offset the reading carries; a key reads in that one
    /// spelling only; and days count on across months, years and leap days.
    /// </summary>
    public sealed class DailyDayTests
    {
        [Fact]
        public void Today_is_the_utc_day_of_the_clock_s_reading_whatever_its_offset()
        {
            Assert.Equal("2026-12-17", Today(new DateTimeOffset(2026, 12, 17, 23, 59, 59, TimeSpan.Zero)));
            Assert.Equal("2026-12-18", Today(new DateTimeOffset(2026, 12, 18, 0, 0, 0, TimeSpan.Zero)));
            Assert.Equal("2026-12-17", Today(new DateTimeOffset(2026, 12, 18, 2, 0, 0, TimeSpan.FromHours(3))));
            Assert.Equal("2026-12-18", Today(new DateTimeOffset(2026, 12, 17, 22, 0, 0, TimeSpan.FromHours(-3))));
        }

        [Theory]
        [InlineData("2026-12-17")]
        [InlineData("2028-02-29")]
        [InlineData("0001-01-01")]
        [InlineData("9999-12-31")]
        public void A_day_s_key_reads_back_to_the_same_key(string key) => Assert.Equal(key, Day(key).Key);

        [Theory]
        [InlineData("2026-12-17", "2026-12")]
        [InlineData("2027-01-01", "2027-01")]
        [InlineData("2028-02-29", "2028-02")]
        [InlineData("0001-01-01", "0001-01")]
        public void A_day_s_month_key_is_the_year_and_the_month_of_its_key(string key, string month) => Assert.Equal(month, Day(key).MonthKey);

        [Theory]
        [InlineData("")]
        [InlineData("2026-1-17")]
        [InlineData("2026-12-7")]
        [InlineData("26-12-17")]
        [InlineData("2026/12/17")]
        [InlineData("17-12-2026")]
        [InlineData("2026-12-17 ")]
        [InlineData(" 2026-12-17")]
        [InlineData("2026-12-17T00:00")]
        [InlineData("2026-02-29")]
        [InlineData("2026-13-01")]
        [InlineData("2026-12-32")]
        [InlineData("+2026-12-17")]
        [InlineData("20261217")]
        public void A_key_of_any_other_spelling_does_not_read(string key) => Assert.Equal(Option.None<DailyDay>(), DailyDay.Parse(key));

        [Fact]
        public void Days_count_on_across_months_years_and_leap_days()
        {
            Assert.Equal("2027-01-01", Day("2026-12-31").Plus(1).Key);
            Assert.Equal("2028-02-29", Day("2028-02-28").Plus(1).Key);
            Assert.Equal("2028-03-01", Day("2028-02-28").Plus(2).Key);
            Assert.Equal("2026-12-16", Day("2026-12-17").Plus(-1).Key);
            Assert.Equal(Day("2026-12-17"), Day("2026-12-17").Plus(0));
        }

        [Fact]
        public void Days_compare_in_calendar_order_and_write_as_their_keys()
        {
            DailyDay today = Day("2026-12-17");
            DailyDay sameDay = Day("2026-12-17");
            DailyDay nextYear = Day("2027-01-02");

            bool[] orders =
            {
                today < nextYear, nextYear > today, today <= sameDay, today >= sameDay, today == sameDay, today != nextYear,
                !(nextYear < today), !(today > sameDay),
            };

            Assert.All(orders, Assert.True);
            Assert.True(today.CompareTo(nextYear) < 0);
            Assert.Equal(today.GetHashCode(), sameDay.GetHashCode());
            Assert.Equal("2026-12-17", today.ToString());
        }

        [Fact]
        public void An_instant_s_day_is_its_UTC_day()
        {
            Assert.Equal("2026-12-17", DailyDay.Of(new DateTimeOffset(2026, 12, 16, 23, 59, 59, TimeSpan.FromHours(-5))).Key);
            Assert.Equal("2026-12-16", DailyDay.Of(new DateTimeOffset(2026, 12, 17, 2, 59, 59, TimeSpan.FromHours(3))).Key);
            Assert.Equal("2026-12-16", DailyDay.Of(new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)).Key);
        }

        /// <summary>The day of a key the test knows is one.</summary>
        internal static DailyDay Day(string key) =>
            DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is not a day's key.");

        private static string Today(DateTimeOffset now) => DailyDay.Today(new FixedTimeProvider(now)).Key;
    }
}
