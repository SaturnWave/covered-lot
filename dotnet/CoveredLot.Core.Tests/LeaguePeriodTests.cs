using System;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A league period (Q184, Q189): a week runs Monday to Monday in UTC and a month is a calendar month in UTC; a day falls
    /// in one of each, keyed by its Monday or its month, across months, years and leap days, and read back from its key and
    /// from no other text; a period's places are final at the end of the day after it; a day counts the days until a later
    /// one; and a player's points in it are their best counted days of it, an opened attempt scoring nothing and not
    /// joining them to it.
    /// </summary>
    public sealed class LeaguePeriodTests
    {
        [Theory]
        [InlineData("2026-12-14", "2026-12-14")]
        [InlineData("2026-12-16", "2026-12-14")]
        [InlineData("2026-12-20", "2026-12-14")]
        [InlineData("2026-12-21", "2026-12-21")]
        [InlineData("2027-01-01", "2026-12-28")]
        [InlineData("2027-01-03", "2026-12-28")]
        [InlineData("2028-03-01", "2028-02-28")]
        public void A_day_s_week_starts_on_the_monday_on_or_before_it_and_is_keyed_by_it(string day, string monday)
        {
            LeaguePeriod week = LeaguePeriod.Of(LeagueKind.Weekly, Day(day));

            Assert.Equal(monday, week.First.Key);
            Assert.Equal(monday, week.Key);
            Assert.Equal(Day(monday).Plus(7), week.Next);
        }

        [Fact]
        public void Every_day_of_three_years_falls_in_the_week_of_the_monday_at_most_6_days_before_it()
        {
            for (DailyDay day = Day("2026-01-01"); day < Day("2029-01-01"); day = day.Plus(1))
            {
                DailyDay monday = LeaguePeriod.Of(LeagueKind.Weekly, day).First;

                Assert.Equal(DayOfWeek.Monday, Calendar(monday).DayOfWeek);
                Assert.InRange((Calendar(day) - Calendar(monday)).Days, 0, 6);
            }
        }

        [Theory]
        [InlineData("2026-12-01", "2026-12", "2026-12-01", "2027-01-01")]
        [InlineData("2026-12-31", "2026-12", "2026-12-01", "2027-01-01")]
        [InlineData("2027-01-01", "2027-01", "2027-01-01", "2027-02-01")]
        [InlineData("2028-02-29", "2028-02", "2028-02-01", "2028-03-01")]
        [InlineData("2027-02-28", "2027-02", "2027-02-01", "2027-03-01")]
        public void A_day_s_month_is_its_calendar_month_keyed_by_its_year_and_month(string day, string key, string first, string next)
        {
            LeaguePeriod month = LeaguePeriod.Of(LeagueKind.Monthly, Day(day));

            Assert.Equal(key, month.Key);
            Assert.Equal(Day(first), month.First);
            Assert.Equal(Day(next), month.Next);
        }

        [Fact]
        public void A_period_holds_its_days_and_no_other()
        {
            LeaguePeriod week = LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-16"));
            LeaguePeriod month = LeaguePeriod.Of(LeagueKind.Monthly, Day("2026-12-16"));

            Assert.True(week.Contains(Day("2026-12-14")));
            Assert.True(week.Contains(Day("2026-12-20")));
            Assert.False(week.Contains(Day("2026-12-13")));
            Assert.False(week.Contains(Day("2026-12-21")));
            Assert.True(month.Contains(Day("2026-12-01")));
            Assert.True(month.Contains(Day("2026-12-31")));
            Assert.False(month.Contains(Day("2026-11-30")));
            Assert.False(month.Contains(Day("2027-01-01")));
        }

        [Theory]
        [InlineData(LeagueKind.Weekly, "2026-12-16", "2026-12-22T00:00:00Z")]
        [InlineData(LeagueKind.Weekly, "2026-12-28", "2027-01-05T00:00:00Z")]
        [InlineData(LeagueKind.Monthly, "2026-12-16", "2027-01-02T00:00:00Z")]
        [InlineData(LeagueKind.Monthly, "2028-02-29", "2028-03-02T00:00:00Z")]
        public void A_period_s_places_are_final_at_the_end_of_the_day_after_it(LeagueKind kind, string day, string final) =>
            Assert.Equal(
                DateTimeOffset.Parse(final, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal),
                LeaguePeriod.Of(kind, Day(day)).FinalAt);

        [Theory]
        [InlineData(LeagueKind.Weekly, "2026-12-16", "2026-12-07")]
        [InlineData(LeagueKind.Weekly, "2027-01-06", "2026-12-28")]
        [InlineData(LeagueKind.Monthly, "2027-01-15", "2026-12")]
        [InlineData(LeagueKind.Monthly, "2028-03-01", "2028-02")]
        public void A_period_s_previous_one_is_the_one_of_its_kind_just_before_it(LeagueKind kind, string day, string key) =>
            Assert.Equal(key, LeaguePeriod.Of(kind, Day(day)).Previous().Key);

        [Fact]
        public void Days_of_one_period_give_the_same_period_and_kinds_differ()
        {
            Assert.Equal(LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-14")), LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-20")));
            Assert.Equal(LeaguePeriod.Of(LeagueKind.Monthly, Day("2026-12-01")), LeaguePeriod.Of(LeagueKind.Monthly, Day("2026-12-31")));
            Assert.NotEqual(LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-01")), LeaguePeriod.Of(LeagueKind.Monthly, Day("2026-12-01")));
        }

        [Fact]
        public void A_kind_that_is_not_a_league_s_has_no_period() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => LeaguePeriod.Of((LeagueKind)2, Day("2026-12-16")));

        [Fact]
        public void A_player_s_points_in_a_week_are_their_best_5_counted_days_of_it_an_opened_one_scoring_nothing()
        {
            PlayerDaily record = PlayerDaily.None
                .Opening(Day("2026-12-13")).Counting(Day("2026-12-13"), Won(4, 4))
                .Opening(Day("2026-12-14")).Counting(Day("2026-12-14"), Won(4, 4))
                .Opening(Day("2026-12-15")).Counting(Day("2026-12-15"), Won(5, 4))
                .Opening(Day("2026-12-16")).Counting(Day("2026-12-16"), Ended(DailyEnd.Failed))
                .Opening(Day("2026-12-17")).Counting(Day("2026-12-17"), Won(6, 4))
                .Opening(Day("2026-12-18")).Counting(Day("2026-12-18"), Ended(DailyEnd.Conceded))
                .Opening(Day("2026-12-19")).Counting(Day("2026-12-19"), Won(3, 3))
                .Opening(Day("2026-12-20"))
                .Opening(Day("2026-12-21")).Counting(Day("2026-12-21"), Won(4, 4));

            Assert.Equal(new LeaguePoints(9), record.PointsIn(LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-16"))));
            Assert.Equal(new LeaguePoints(3), record.PointsIn(LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-21"))));
            Assert.Equal(new LeaguePoints(3), record.PointsIn(LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-07"))));
        }

        [Fact]
        public void A_player_s_points_in_a_month_are_their_best_20_counted_days_of_it()
        {
            PlayerDaily record = PlayerDaily.None.Opening(Day("2026-11-30")).Counting(Day("2026-11-30"), Won(4, 4));
            for (DailyDay day = Day("2026-12-01"); day <= Day("2026-12-31"); day = day.Plus(1))
            {
                record = record.Opening(day).Counting(day, day.Key.EndsWith('0') ? Won(4, 4) : Won(5, 4));
            }

            Assert.Equal(new LeaguePoints(43), record.PointsIn(LeaguePeriod.Of(LeagueKind.Monthly, Day("2026-12-16"))));
            Assert.Equal(new LeaguePoints(3), record.PointsIn(LeaguePeriod.Of(LeagueKind.Monthly, Day("2026-11-16"))));
        }

        [Theory]
        [InlineData(LeagueKind.Weekly, "2026-12-14")]
        [InlineData(LeagueKind.Weekly, "2026-12-28")]
        [InlineData(LeagueKind.Weekly, "2028-02-28")]
        [InlineData(LeagueKind.Monthly, "2026-12")]
        [InlineData(LeagueKind.Monthly, "2028-02")]
        public void A_period_reads_back_from_its_key(LeagueKind kind, string key)
        {
            Assert.True(LeaguePeriod.Parse(kind, key).TryGet(out LeaguePeriod? period), key + " reads.");
            Assert.Equal((kind, key), (period!.Kind, period.Key));
        }

        [Theory]
        [InlineData(LeagueKind.Weekly, "2026-12-15")]
        [InlineData(LeagueKind.Weekly, "2026-12")]
        [InlineData(LeagueKind.Weekly, "2026-12-14 ")]
        [InlineData(LeagueKind.Weekly, "2026-02-30")]
        [InlineData(LeagueKind.Monthly, "2026-12-01")]
        [InlineData(LeagueKind.Monthly, "2026-13")]
        [InlineData(LeagueKind.Monthly, "2026-1")]
        [InlineData(LeagueKind.Monthly, "")]
        public void A_period_reads_from_no_text_but_its_key(LeagueKind kind, string text) =>
            Assert.False(LeaguePeriod.Parse(kind, text).TryGet(out LeaguePeriod? _), "'" + text + "' reads.");

        [Fact]
        public void A_day_counts_the_days_until_a_later_one_and_none_until_an_earlier_one()
        {
            Assert.Equal(0, Day("2026-12-16").DaysUntil(Day("2026-12-16")));
            Assert.Equal(1, Day("2026-12-31").DaysUntil(Day("2027-01-01")));
            Assert.Equal(366, Day("2028-01-01").DaysUntil(Day("2029-01-01")));
            Assert.Throws<ArgumentOutOfRangeException>(() => Day("2026-12-16").DaysUntil(Day("2026-12-15")));
        }

        [Fact]
        public void A_counted_day_of_any_end_joins_a_player_to_its_periods_and_an_opened_one_does_not()
        {
            PlayerDaily opened = PlayerDaily.None.Opening(Day("2026-12-16"));
            PlayerDaily failed = opened.Counting(Day("2026-12-16"), Ended(DailyEnd.Failed));
            LeaguePeriod week = LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-16"));

            Assert.False(opened.HasCountedDayIn(week));
            Assert.True(failed.HasCountedDayIn(week));
            Assert.True(failed.HasCountedDayIn(LeaguePeriod.Of(LeagueKind.Monthly, Day("2026-12-16"))));
            Assert.False(failed.HasCountedDayIn(week.Previous()));
        }

        [Fact]
        public void A_player_with_no_counted_day_in_a_period_has_no_points() =>
            Assert.Equal(default, PlayerDaily.None.Opening(Day("2026-12-16")).PointsIn(LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-16"))));

        private static DailyResult Won(int peak, int par) => new(DailyEnd.Won, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(par)));

        private static DailyResult Ended(DailyEnd end) => new(end, new Peak(new CapacityCount(4)), new PeakPar(new CapacityCount(4)));

        [Theory]
        [InlineData(LeagueKind.Weekly, "2026-12-20", "2026-12-21")]
        [InlineData(LeagueKind.Weekly, "2026-12-28", "2027-01-04")]
        [InlineData(LeagueKind.Monthly, "2026-12-01", "2027-01")]
        [InlineData(LeagueKind.Monthly, "2027-02-28", "2027-03")]
        public void The_following_period_is_the_one_its_end_starts(LeagueKind kind, string day, string followingKey)
        {
            LeaguePeriod period = LeaguePeriod.Of(kind, Day(day));

            Assert.Equal(followingKey, period.Following().Key);
            Assert.Equal(period.Next, period.Following().First);
            Assert.Equal(period, period.Following().Previous());
        }

        private static DailyDay Day(string key) => DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is no day.");

        private static DateTime Calendar(DailyDay day) => DateTime.ParseExact(day.Key, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
