using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The league's close (docs/league-server.md section 3), on a Cloud Save kept in memory. Once a period is final, on the
    /// Tuesday after its week or the 2nd after its month, the first member back closes their group: each member who stood
    /// in it to the end is given their place by their final points (Q187), in place of the group in their record, and is
    /// answered it once; a player who left or deleted their data is not ranked, and a group that closed without the
    /// player leaves their record. The hourly cleanup closes the groups that no member came back to, within its budget
    /// and on from its mark, deletes each final period's join count, and writes the coming periods' join counts at zero.
    /// A close or a cleanup that runs again writes no result twice.
    /// </summary>
    public sealed class LeagueCloseTests
    {
        private const string First = "player-a";
        private const string Second = "player-b";
        private const string Third = "player-c";

        /// <summary>The Monday of the week of 7 December 2026, whose results are final on Tuesday 15 December at 00:00 UTC.</summary>
        private static readonly DailyDay LastMonday = DailyDayTests.Day("2026-12-07");

        private static readonly DateTimeOffset LastMondayNoon = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

        /// <summary>Half an hour after that week's results are final.</summary>
        private static readonly DateTimeOffset TuesdayEarly = new(2026, 12, 15, 0, 30, 0, TimeSpan.Zero);

        private static readonly LeaguePeriod LastWeek = LeaguePeriod.Of(LeagueKind.Weekly, LastMonday);
        private static readonly LeaguePeriod December = LeaguePeriod.Of(LeagueKind.Monthly, LastMonday);
        private static readonly LeagueGroup LastWeekFirstGroup = new(LastWeek, 0);

        private readonly MemoryDailyCloud _daily = new();
        private readonly MemoryLeagueCloud _cloud;

        public LeagueCloseTests() => _cloud = new MemoryLeagueCloud(_daily);

        [Fact]
        public async Task The_first_member_back_once_the_week_is_final_closes_the_group_shares_places_and_is_answered_their_result_once()
        {
            await JoinLastWeekAsync(First, peak: 4);
            await JoinLastWeekAsync(Second, peak: 4);
            await JoinLastWeekAsync(Third, peak: 6);

            GetLeagueAnswer answer = await LeagueOf(First, TuesdayEarly).GetAsync(withMonth: false);
            GetLeagueAnswer again = await LeagueOf(First, TuesdayEarly).GetAsync(withMonth: false);

            Assert.EndsWith(
                "\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":3,\"points\":3,\"band\":\"first\"}]}",
                Text(answer),
                StringComparison.Ordinal);
            Assert.EndsWith("\"results\":[]}", Text(again), StringComparison.Ordinal);
            Assert.Equal(WeekResult(1, 3, 3, LeagueBand.First), Fields(ResultOf(Second, LastWeek)));
            Assert.Equal(WeekResult(3, 3, 1, LeagueBand.Third), Fields(ResultOf(Third, LastWeek)));
            Assert.Equal(new[] { true, false, false }, new[] { First, Second, Third }.Select(player => Assert.Single(_cloud.RecordOf(player).Results).Seen));
            Assert.All(new[] { First, Second, Third }, player => Assert.Equal(Option.None<LeagueGroup>(), _cloud.RecordOf(player).GroupIn(LastWeek)));
            Assert.Empty(_cloud.MembersOf(LastWeekFirstGroup));
            Assert.Single(_cloud.Calls, call => call == "delete group " + LeagueItems.OfGroup(LastWeekFirstGroup));
        }

        [Theory]
        [InlineData("2026-12-14T23:59:59Z", false)]
        [InlineData("2026-12-15T00:00:00Z", true)]
        public async Task A_week_closes_once_its_results_are_final_on_the_Tuesday_after_it(string now, bool isClosed)
        {
            await JoinLastWeekAsync(First, peak: 4);

            await LeagueOf(First, Instant(now)).GetAsync(withMonth: false);

            Assert.Equal(isClosed, _cloud.RecordOf(First).ResultIn(LastWeek).HasValue);
            Assert.Equal(isClosed ? 0 : 1, _cloud.MembersOf(LastWeekFirstGroup).Count);
        }

        [Fact]
        public async Task A_week_s_band_is_the_tag_beside_the_name_all_the_next_week_once_the_week_is_final()
        {
            await JoinLastWeekAsync(First, peak: 4);
            await JoinLastWeekAsync(Second, peak: 5);
            CountAWin(First, DailyDayTests.Day("2026-12-14"), peak: 4);
            CountAWin(Second, DailyDayTests.Day("2026-12-15"), peak: 4);

            string notFinal = Text(await LeagueOf(First, Instant("2026-12-14T12:00:00Z")).GetAsync(withMonth: false));
            _ = await LeagueOf(First, TuesdayEarly).GetAsync(withMonth: false);
            string final = Text(await LeagueOf(Second, TuesdayEarly).GetAsync(withMonth: false));

            Assert.Contains("\"rows\":[{\"name\":[7,7],\"points\":3,\"place\":1,\"you\":true}]", notFinal, StringComparison.Ordinal);
            Assert.Contains(
                "\"rows\":[{\"name\":[7,7],\"tag\":\"first\",\"points\":3,\"place\":1},{\"name\":[7,7],\"tag\":\"second\",\"points\":3,\"place\":1,\"you\":true}]",
                final,
                StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_member_who_missed_the_week_just_before_has_no_tag()
        {
            await JoinLastWeekAsync(First, peak: 4);
            CountAWin(First, DailyDayTests.Day("2026-12-22"), peak: 4);

            string answer = Text(await LeagueOf(First, Instant("2026-12-22T00:30:00Z")).GetAsync(withMonth: false));

            Assert.Contains("\"rows\":[{\"name\":[7,7],\"points\":3,\"place\":1,\"you\":true}]", answer, StringComparison.Ordinal);
            Assert.Equal(LeagueBand.First, ResultOf(First, LastWeek).Band);
        }

        [Theory]
        [InlineData("2027-01-01T23:59:59Z", false)]
        [InlineData("2027-01-02T00:00:00Z", true)]
        public async Task A_month_closes_once_its_results_are_final_on_the_2nd_of_the_next_month(string now, bool isClosed)
        {
            await JoinLastWeekAsync(First, peak: 4);

            await LeagueOf(First, Instant(now)).GetAsync(withMonth: false);

            Assert.Equal(isClosed, _cloud.RecordOf(First).ResultIn(December).HasValue);
            Assert.Equal(isClosed ? 0 : 1, _cloud.MembersOf(new LeagueGroup(December, 0)).Count);
            Assert.True(_cloud.RecordOf(First).ResultIn(LastWeek).HasValue);
        }

        [Fact]
        public async Task A_member_who_left_or_deleted_their_data_is_not_ranked_and_the_group_leaves_a_left_member_s_record()
        {
            await JoinLastWeekAsync(First, peak: 6);
            await JoinLastWeekAsync(Second, peak: 4);
            await JoinLastWeekAsync(Third, peak: 4);
            await LeagueOf(Second, LastMondayNoon).LeaveAsync();
            await LeagueOf(Third, LastMondayNoon).DeleteEntriesAsync();
            _cloud.ChangeRecord(Third, record => LeagueRecord.None);

            await LeagueOf(First, TuesdayEarly).GetAsync(withMonth: false);
            GetLeagueAnswer left = await LeagueOf(Second, TuesdayEarly).GetAsync(withMonth: false);

            Assert.Equal(WeekResult(1, 1, 1, LeagueBand.First), Fields(ResultOf(First, LastWeek)));
            Assert.EndsWith("\"results\":[]}", Text(left), StringComparison.Ordinal);
            Assert.Equal(Option.None<LeagueGroup>(), _cloud.RecordOf(Second).GroupIn(LastWeek));
            Assert.Equal(Option.None<LeagueResult>(), _cloud.RecordOf(Second).ResultIn(LastWeek));
            Assert.Equal(LeagueRecord.None, _cloud.RecordOf(Third));
        }

        [Fact]
        public async Task A_close_that_runs_again_before_the_group_is_deleted_keeps_each_result_and_place_and_writes_none_again()
        {
            await JoinLastWeekAsync(First, peak: 4);
            await JoinLastWeekAsync(Second, peak: 5);
            IReadOnlyList<LeagueMember> members = _cloud.MembersOf(LastWeekFirstGroup);
            var close = new LeagueClose(_cloud);
            await close.CloseAsync(LastWeekFirstGroup);
            foreach (LeagueMember member in members)
            {
                _cloud.WriteEntry(LastWeekFirstGroup, member.Key, member.Entry);
            }

            int before = _cloud.Calls.Count;
            await close.CloseAsync(LastWeekFirstGroup);

            Assert.DoesNotContain(_cloud.Calls.Skip(before), call => call.StartsWith("write", StringComparison.Ordinal));
            Assert.Equal(WeekResult(2, 2, 2, LeagueBand.Second), Fields(ResultOf(Second, LastWeek)));
            Assert.Single(_cloud.RecordOf(First).Results);
            Assert.Empty(_cloud.MembersOf(LastWeekFirstGroup));
        }

        [Fact]
        public async Task A_member_s_record_another_call_wrote_first_is_read_again_and_given_its_result_once()
        {
            await JoinLastWeekAsync(First, peak: 4);
            await JoinLastWeekAsync(Second, peak: 4);
            _cloud.BeforeNextRecordWrite(() => _cloud.ChangeRecord(First, record => record));
            int before = _cloud.Calls.Count;

            await new LeagueClose(_cloud).CloseAsync(LastWeekFirstGroup);

            Assert.Equal(2, _cloud.Calls.Skip(before).Count(call => call == "write record " + First));
            Assert.Single(_cloud.RecordOf(First).Results);
            Assert.Single(_cloud.RecordOf(Second).Results);
        }

        [Fact]
        public async Task A_member_s_record_another_call_keeps_changing_fails_the_close_and_leaves_the_group_to_the_next()
        {
            await JoinLastWeekAsync(First, peak: 4);
            for (int write = 1; write <= League.PlayerWriteAttempts; write++)
            {
                _cloud.BeforeNextRecordWrite(() => _cloud.ChangeRecord(First, record => record));
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => new LeagueClose(_cloud).CloseAsync(LastWeekFirstGroup));
            Assert.Single(_cloud.MembersOf(LastWeekFirstGroup));
            await new LeagueClose(_cloud).CloseAsync(LastWeekFirstGroup);

            Assert.Single(_cloud.RecordOf(First).Results);
            Assert.Empty(_cloud.MembersOf(LastWeekFirstGroup));
        }

        [Fact]
        public async Task The_cleanup_closes_the_groups_no_member_came_back_to_and_deletes_the_final_week_s_join_count()
        {
            for (int index = 0; index < 31; index++)
            {
                await JoinLastWeekAsync(PlayerNumber(index), peak: 4);
            }

            await CleanupAt(TuesdayEarly).RunAsync();

            Assert.Empty(_cloud.MembersOf(LastWeekFirstGroup));
            Assert.Empty(_cloud.MembersOf(new LeagueGroup(LastWeek, 1)));
            Assert.Equal(WeekResult(1, 30, 3, LeagueBand.First), Fields(ResultOf(PlayerNumber(29), LastWeek)));
            Assert.Equal(WeekResult(1, 1, 3, LeagueBand.First), Fields(ResultOf(PlayerNumber(30), LastWeek)));
            Assert.False(_cloud.HasJoinItem(LastWeek));
            Assert.Equal(31, _cloud.JoinedIn(December));
        }

        [Fact]
        public async Task The_cleanup_writes_the_coming_week_s_and_month_s_join_counts_at_zero_and_leaves_a_part_written_before()
        {
            var comingWeek = LeaguePeriod.Of(LeagueKind.Weekly, DailyDayTests.Day("2026-12-21"));
            var comingMonth = LeaguePeriod.Of(LeagueKind.Monthly, DailyDayTests.Day("2027-01-01"));
            _cloud.JoinThrough(comingWeek, PartNumber.Of(3));

            await CleanupAt(TuesdayEarly).RunAsync();
            int before = _cloud.Calls.Count;
            await CleanupAt(TuesdayEarly.AddHours(1)).RunAsync();

            Assert.Equal(
                PartNumber.All.Where(part => part.Value != 3).Select(part => WriteOf(comingWeek, part))
                    .Concat(PartNumber.All.Select(part => WriteOf(comingMonth, part))),
                _cloud.Calls.Take(before).Where(call => call.StartsWith("write", StringComparison.Ordinal)));
            Assert.Equal(1, _cloud.JoinedIn(comingWeek));
            Assert.Equal(0, _cloud.JoinedIn(comingMonth));
            Assert.DoesNotContain(_cloud.Calls.Skip(before), call => call.StartsWith("write", StringComparison.Ordinal));
        }

        [Fact]
        public async Task A_final_week_its_count_was_written_for_at_zero_and_no_one_joined_has_its_join_count_deleted()
        {
            var week = LeaguePeriod.Of(LeagueKind.Weekly, DailyDayTests.Day("2026-12-14"));

            await CleanupAt(new DateTimeOffset(2026, 12, 8, 0, 30, 0, TimeSpan.Zero)).RunAsync();
            bool isWrittenBefore = _cloud.HasJoinItem(week);
            await CleanupAt(new DateTimeOffset(2026, 12, 22, 0, 30, 0, TimeSpan.Zero)).RunAsync();

            Assert.True(isWrittenBefore);
            Assert.False(_cloud.HasJoinItem(week));
            Assert.Contains("delete join " + LeagueItems.OfPeriod(week), _cloud.Calls);
        }

        [Fact]
        public async Task The_cleanup_starts_no_close_once_its_budget_is_spent_and_the_next_run_goes_on_from_its_mark()
        {
            for (int index = 0; index < 61; index++)
            {
                await JoinLastWeekAsync(PlayerNumber(index), peak: 4);
            }

            var clock = new MovingTimeProvider(TuesdayEarly);
            _cloud.OnEachCall(() => clock.Advance(TimeSpan.FromSeconds(0.1)));
            await new LeagueCleanup(_cloud, clock).RunAsync();
            int closed = Single(_cloud.MarkOf(LastWeek)).Group;
            int[] membersLeft = Enumerable.Range(0, 3).Select(group => _cloud.MembersOf(new LeagueGroup(LastWeek, group)).Count).ToArray();
            await new LeagueCleanup(_cloud, clock).RunAsync();

            Assert.InRange(closed, 1, 2);
            Assert.Equal(new[] { 30, 30, 1 }.Select((count, group) => group < closed ? 0 : count), membersLeft);
            Assert.All(Enumerable.Range(0, 3), group => Assert.Empty(_cloud.MembersOf(new LeagueGroup(LastWeek, group))));
            Assert.False(_cloud.HasJoinItem(LastWeek));
            Assert.All(Enumerable.Range(0, 61), index => Assert.True(_cloud.RecordOf(PlayerNumber(index)).ResultIn(LastWeek).HasValue));
        }

        [Fact]
        public async Task A_cleanup_run_again_writes_and_deletes_nothing_more()
        {
            await JoinLastWeekAsync(First, peak: 4);
            await CleanupAt(TuesdayEarly).RunAsync();
            int before = _cloud.Calls.Count;

            await CleanupAt(TuesdayEarly).RunAsync();

            Assert.All(_cloud.Calls.Skip(before), call => Assert.StartsWith("read", call, StringComparison.Ordinal));
            Assert.Single(_cloud.RecordOf(First).Results);
        }

        /// <summary>
        /// The player's counted daily on the Monday of the week of 7 December, won at the peak given against a par of 4, and
        /// their league call that day, which joins that week's group and December's.
        /// </summary>
        private async Task JoinLastWeekAsync(string player, int peak)
        {
            CountAWin(player, LastMonday, peak);
            await LeagueOf(player, LastMondayNoon).GetAsync(withMonth: false);
        }

        /// <summary>The player's counted daily of the day, won at the peak given against a par of 4.</summary>
        private void CountAWin(string player, DailyDay day, int peak) => _daily.ChangeRecord(player, record => record.Opening(day).Counting(
            day, new DailyResult(DailyEnd.Won, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(4)))));

        private League LeagueOf(string player, DateTimeOffset now) =>
            new(_cloud, player, new FixedTimeProvider(now), new ScriptedPartSpread(PartNumber.Of(0)), new LeagueNames(bound => 7));

        private LeagueCleanup CleanupAt(DateTimeOffset now) => new(_cloud, new FixedTimeProvider(now));

        private LeagueResult ResultOf(string player, LeaguePeriod period) => Single(_cloud.RecordOf(player).ResultIn(period));

        /// <summary>A result of the week of 7 December, in the order of <see cref="Fields"/>.</summary>
        private static (LeagueKind, string, int, int, int, LeagueBand) WeekResult(int place, int size, int points, LeagueBand band) =>
            (LeagueKind.Weekly, "2026-12-07", place, size, points, band);

        private static (LeagueKind, string, int, int, int, LeagueBand) Fields(LeagueResult result) =>
            (result.Kind, result.Period, result.Place.Value, result.Size, result.Points.Value, result.Band);

        private static string WriteOf(LeaguePeriod period, PartNumber part) => "write join " + LeagueItems.OfPeriod(period) + " " + JoinParts.KeyOf(part);

        private static string PlayerNumber(int index) => "player-" + index.ToString("D2", CultureInfo.InvariantCulture);

        private static DateTimeOffset Instant(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

        private static string Text(GetLeagueAnswer answer) => JsonConvert.SerializeObject(answer);

        private static T Single<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");
    }
}
