using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A league period on the phone's days (Q184, Q189): on every day of three years it is the module's own period, with the
    /// same key, first day and number of days; it reads back from its key and from no other text; its days count from 1; and
    /// it knows the period that follows it.
    /// </summary>
    public sealed class LeagueSpanTests
    {
        [Theory]
        [InlineData(LeagueKind.Weekly)]
        [InlineData(LeagueKind.Monthly)]
        public void On_every_day_of_three_years_it_is_the_module_s_period(LeagueKind kind)
        {
            for (UtcDay day = Day("2026-01-01"); day < Day("2029-01-01"); day = new UtcDay(day.Number + 1))
            {
                LeagueSpan span = LeagueSpan.Of(kind, day);
                LeaguePeriod period = LeaguePeriod.Of(kind, ModuleDay(day));

                Assert.Equal((kind, period.Key, period.First.Key), (span.Kind, span.Key, DailyLevel.KeyOf(span.First)));
                Assert.Equal(period.Next.Key, DailyLevel.KeyOf(span.DayAt(span.Days)));
                Assert.Equal(day, span.DayAt(span.NumberOf(day) - 1));
                Assert.True(LeagueSpan.Of(kind, new UtcDay(span.First.Number - 1)).IsJustBefore(span));
            }
        }

        [Theory]
        [InlineData(LeagueKind.Weekly, "2026-12-14")]
        [InlineData(LeagueKind.Weekly, "2028-02-28")]
        [InlineData(LeagueKind.Monthly, "2026-12")]
        [InlineData(LeagueKind.Monthly, "2028-02")]
        public void It_reads_back_from_its_key(LeagueKind kind, string key)
        {
            Assert.True(LeagueSpan.Named(kind, key).TryGet(out LeagueSpan span), key + " reads.");
            Assert.Equal((kind, key), (span.Kind, span.Key));
        }

        [Theory]
        [InlineData(LeagueKind.Weekly, "2026-12-15")]
        [InlineData(LeagueKind.Weekly, "2026-12")]
        [InlineData(LeagueKind.Weekly, "")]
        [InlineData(LeagueKind.Monthly, "2026-12-01")]
        [InlineData(LeagueKind.Monthly, "2026-13")]
        [InlineData(LeagueKind.Monthly, "")]
        public void It_reads_from_no_text_but_its_key(LeagueKind kind, string text) =>
            Assert.False(LeagueSpan.Named(kind, text).HasValue, "'" + text + "' reads.");

        [Fact]
        public void A_week_and_a_month_that_begin_on_one_day_are_two_periods()
        {
            LeagueSpan week = LeagueSpan.Of(LeagueKind.Weekly, Day("2027-02-01"));
            LeagueSpan month = LeagueSpan.Of(LeagueKind.Monthly, Day("2027-02-01"));

            Assert.Equal(week.First, month.First);
            Assert.NotEqual(week, month);
            Assert.False(LeagueSpan.Of(LeagueKind.Weekly, Day("2027-01-31")).IsJustBefore(month));
        }

        [Fact]
        public void The_week_that_1970_began_in_holds_only_its_days_from_then_on()
        {
            LeagueSpan week = LeagueSpan.Of(LeagueKind.Weekly, new UtcDay(0));

            Assert.Equal((new UtcDay(0), 4), (week.First, week.Days));
            Assert.True(week.IsJustBefore(LeagueSpan.Of(LeagueKind.Weekly, new UtcDay(4))));
        }

        private static UtcDay Day(string key) => DailyLevel.DayOf(key).TryGet(out UtcDay day) ? day : throw new XunitException(key + " is no day.");

        private static DailyDay ModuleDay(UtcDay day) =>
            DailyDay.Parse(DailyLevel.KeyOf(day)).TryGet(out DailyDay read) ? read : throw new XunitException(day + " is no day of the module's.");
    }
}
