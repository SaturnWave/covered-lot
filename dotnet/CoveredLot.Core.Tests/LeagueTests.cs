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
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The league's server side (docs/league-server.md), on a Cloud Save kept in memory. A player joins the week's and the
    /// month's group at their first league call after their first counted daily of the period, whatever its end (Q188,
    /// Q189); groups fill in order of arrival, 30 a week and 100 a month (Q186); the standings share places (Q187); a call
    /// writes a player's entry only when its copy differs, and reads the month's group only when asked; results are shown
    /// once; a write that meets another call's tries again, counting the arrival once; leaving takes the entries out of
    /// this period's groups and coming back puts them in the same ones; and deleting takes them out of every group listed.
    /// Until last week's or last month's places are final, one who has been in the league before joins it with a result that
    /// came late.
    /// </summary>
    public sealed class LeagueTests
    {
        private const string Player = "player-of-the-test";

        /// <summary>A Wednesday: its week runs from Monday 14 December 2026, five days left, and its month has 16 days left.</summary>
        private static readonly DateTimeOffset WednesdayNoon = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

        /// <summary>The Monday of that week, when the week before is not final yet: a call then closes none of its groups.</summary>
        private static readonly DateTimeOffset MondayNoon = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

        private static readonly DailyDay LastMonday = Day("2026-12-07");
        private static readonly DailyDay LastSunday = Day("2026-12-13");
        private static readonly DailyDay Monday = Day("2026-12-14");
        private static readonly DailyDay Tuesday = Day("2026-12-15");
        private static readonly DailyDay Wednesday = Day("2026-12-16");
        private static readonly LeaguePeriod LastWeek = LeaguePeriod.Of(LeagueKind.Weekly, LastMonday);
        private static readonly LeaguePeriod Week = LeaguePeriod.Of(LeagueKind.Weekly, Wednesday);
        private static readonly LeaguePeriod Month = LeaguePeriod.Of(LeagueKind.Monthly, Wednesday);

        private readonly MemoryDailyCloud _daily = new();
        private readonly MemoryLeagueCloud _cloud;

        public LeagueTests() => _cloud = new MemoryLeagueCloud(_daily);

        [Fact]
        public async Task A_player_without_a_counted_daily_this_week_has_not_started_and_nothing_is_written()
        {
            _daily.ChangeRecord(Player, record => record.Opening(Wednesday));

            GetLeagueAnswer answer = await LeagueOf(Player).GetAsync(withMonth: true);

            Assert.Equal("{\"week\":{\"state\":\"not-started\"},\"month\":{\"state\":\"not-started\"},\"results\":[]}", Text(answer));
            Assert.Equal(new[] { "read player " + Player }, _cloud.Calls);
            Assert.Equal(LeagueRecord.None, _cloud.RecordOf(Player));
        }

        [Theory]
        [InlineData(DailyEnd.Won, 3)]
        [InlineData(DailyEnd.Failed, 0)]
        [InlineData(DailyEnd.Conceded, 0)]
        public async Task A_counted_daily_of_any_end_joins_the_week_s_and_the_month_s_first_group_named_and_scored(DailyEnd end, int points)
        {
            Count(Player, Wednesday, end, 4);

            GetLeagueAnswer answer = await LeagueOf(Player, name: 7).GetAsync(withMonth: true);

            string row = "{\"name\":[7,7],\"points\":" + Number(points) + ",\"place\":1,\"you\":true}";
            Assert.Equal(
                "{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":[" + row + "]},"
                + "\"month\":{\"state\":\"standings\",\"period\":\"2026-12\",\"days-left\":16,\"rows\":[" + row + "]},\"results\":[]}",
                Text(answer));
            Assert.Equal(
                "{\"v\":1,\"name\":[7,7],\"groups\":[{\"kind\":\"weekly\",\"period\":\"2026-12-14\",\"group\":0},"
                + "{\"kind\":\"monthly\",\"period\":\"2026-12\",\"group\":0}],\"results\":[]}",
                _cloud.RecordOf(Player).ToJson().ToString(Formatting.None));
            Assert.Equal(new[] { new LeagueMember(Player, new LeagueEntry(Badges.Of(7, 7), Option.None<LeagueBand>(), new LeaguePoints(points))) }, _cloud.MembersOf(new LeagueGroup(Week, 0)));
        }

        [Fact]
        public async Task Players_fill_a_week_s_groups_of_30_and_a_month_s_of_100_in_their_order_of_arrival()
        {
            for (int index = 0; index <= 30; index++)
            {
                Count(PlayerNumber(index), Wednesday, DailyEnd.Won, 4);
                await LeagueOf(PlayerNumber(index)).GetAsync(withMonth: false);
            }

            Assert.Equal(31, _cloud.JoinedIn(Week));
            Assert.Equal(Enumerable.Range(0, 30).Select(PlayerNumber).OrderBy(key => key, StringComparer.Ordinal), _cloud.MembersOf(new LeagueGroup(Week, 0)).Select(member => member.Key));
            Assert.Equal(new[] { PlayerNumber(30) }, _cloud.MembersOf(new LeagueGroup(Week, 1)).Select(member => member.Key));
            Assert.Equal(31, _cloud.MembersOf(new LeagueGroup(Month, 0)).Count);
            Assert.Equal(new LeagueGroup(Week, 1), Single(_cloud.RecordOf(PlayerNumber(30)).GroupIn(Week)));
        }

        [Fact]
        public async Task The_standings_go_from_the_most_points_down_share_equal_points_places_and_order_them_by_name()
        {
            Count("first", Wednesday, DailyEnd.Won, 5);
            Count("second", Wednesday, DailyEnd.Won, 4);
            Count("third", Wednesday, DailyEnd.Won, 4);
            await LeagueOf("first", name: 1).GetAsync(withMonth: false);
            await LeagueOf("second", name: 3).GetAsync(withMonth: false);

            GetLeagueAnswer answer = await LeagueOf("third", name: 2).GetAsync(withMonth: false);

            Assert.Equal(
                "{\"week\":{\"state\":\"standings\",\"period\":\"2026-12-14\",\"days-left\":5,\"rows\":["
                + "{\"name\":[2,2],\"points\":3,\"place\":1,\"you\":true},{\"name\":[3,3],\"points\":3,\"place\":1},{\"name\":[1,1],\"points\":2,\"place\":3}]},"
                + "\"results\":[]}",
                Text(answer));
        }

        [Fact]
        public async Task A_sign_chosen_since_the_last_call_stands_beside_the_name_in_both_groups_from_the_next_one_on()
        {
            Count(Player, Wednesday, DailyEnd.Won, 4);
            string before = Text(await LeagueOf(Player).GetAsync(withMonth: true));
            _cloud.ChangeRecord(Player, record => record.WithSign(Option.Some(PlayerSign.Snail)));

            string after = Text(await LeagueOf(Player).GetAsync(withMonth: true));

            Assert.Equal(before.Replace("\"name\":[7,7]", "\"name\":[7,7],\"sign\":\"snail\"", StringComparison.Ordinal), after);
            Assert.All(new[] { Week, Month }, period => Assert.Equal(Badges.Of(7, 7, PlayerSign.Snail), Single(_cloud.MembersOf(new LeagueGroup(period, 0))).Entry.Badge));
        }

        [Fact]
        public async Task A_call_writes_the_player_s_entries_only_when_their_points_changed_and_reads_the_month_s_entry_alone()
        {
            Count(Player, Monday, DailyEnd.Won, 4);
            await LeagueOf(Player).GetAsync(withMonth: false);
            int before = _cloud.Calls.Count;

            await LeagueOf(Player).GetAsync(withMonth: false);
            Count(Player, Tuesday, DailyEnd.Won, 5);
            await LeagueOf(Player).GetAsync(withMonth: false);

            string week = LeagueItems.OfGroup(new LeagueGroup(Week, 0));
            string month = LeagueItems.OfGroup(new LeagueGroup(Month, 0));
            Assert.Equal(
                new[]
                {
                    "read player " + Player, "read members " + week, "read entry " + month + " " + Player,
                    "read player " + Player, "read members " + week, "write entry " + week + " " + Player,
                    "read entry " + month + " " + Player, "write entry " + month + " " + Player,
                },
                _cloud.Calls.Skip(before));
            Assert.Equal(new LeaguePoints(5), Single(_cloud.MembersOf(new LeagueGroup(Month, 0))).Entry.Points);
        }

        [Fact]
        public async Task A_player_s_first_call_after_their_first_counted_daily_makes_these_reads_and_writes()
        {
            Count(Player, Wednesday, DailyEnd.Won, 4);

            await LeagueOf(Player).GetAsync(withMonth: false);

            string weekJoin = LeagueItems.OfPeriod(Week);
            string monthJoin = LeagueItems.OfPeriod(Month);
            string week = LeagueItems.OfGroup(new LeagueGroup(Week, 0));
            string month = LeagueItems.OfGroup(new LeagueGroup(Month, 0));
            Assert.Equal(
                new[]
                {
                    "read player " + Player, "read join " + weekJoin, "write join " + weekJoin + " part-0", "read join " + monthJoin,
                    "write join " + monthJoin + " part-0", "write record " + Player, "read members " + week, "write entry " + week + " " + Player,
                    "read entry " + month + " " + Player, "write entry " + month + " " + Player,
                },
                _cloud.Calls);
        }

        [Fact]
        public async Task Results_not_shown_before_are_answered_once_and_kept()
        {
            Count(Player, LastMonday, DailyEnd.Won, 4);
            await LeagueOf(Player, WednesdayNoon.AddDays(-9)).GetAsync(withMonth: false);
            _cloud.ChangeRecord(Player, record => LeagueRecord.FromJson(JObject.Parse(
                "{\"v\":1,\"name\":[7,7],\"groups\":[{\"kind\":\"monthly\",\"period\":\"2026-12\",\"group\":0}],\"results\":["
                + "{\"kind\":\"weekly\",\"period\":\"2026-11-30\",\"place\":2,\"size\":30,\"points\":14,\"band\":\"second\",\"seen\":true},"
                + "{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":31,\"points\":3,\"band\":\"first\",\"seen\":false}]}")));

            GetLeagueAnswer first = await LeagueOf(Player).GetAsync(withMonth: false);
            GetLeagueAnswer second = await LeagueOf(Player).GetAsync(withMonth: false);

            Assert.EndsWith("\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":31,\"points\":3,\"band\":\"first\"}]}", Text(first), StringComparison.Ordinal);
            Assert.EndsWith("\"results\":[]}", Text(second), StringComparison.Ordinal);
            Assert.All(_cloud.RecordOf(Player).Results, kept => Assert.True(kept.Seen));
            Assert.Equal(2, _cloud.RecordOf(Player).Results.Count);
        }

        [Fact]
        public async Task A_record_another_call_wrote_between_read_and_write_is_read_again_and_the_arrival_counted_once()
        {
            Count(Player, LastMonday, DailyEnd.Won, 4);
            await LeagueOf(Player, WednesdayNoon.AddDays(-9)).GetAsync(withMonth: false);
            Count(Player, Monday, DailyEnd.Won, 4);
            _cloud.BeforeNextRecordWrite(() => _cloud.ChangeRecord(Player, record => record));
            int before = _cloud.Calls.Count;

            await LeagueOf(Player, MondayNoon).GetAsync(withMonth: false);

            Assert.Equal(1, _cloud.JoinedIn(Week));
            Assert.Equal(2, _cloud.Calls.Skip(before).Count(call => call == "write record " + Player));
            Assert.Equal(new LeagueGroup(Week, 0), Single(_cloud.RecordOf(Player).GroupIn(Week)));
        }

        [Fact]
        public async Task A_record_another_call_keeps_changing_fails_the_call_after_three_writes()
        {
            Count(Player, LastMonday, DailyEnd.Won, 4);
            await LeagueOf(Player, WednesdayNoon.AddDays(-9)).GetAsync(withMonth: false);
            Count(Player, Monday, DailyEnd.Won, 4);
            for (int write = 1; write <= League.PlayerWriteAttempts; write++)
            {
                _cloud.BeforeNextRecordWrite(() => _cloud.ChangeRecord(Player, record => record));
            }

            await Assert.ThrowsAsync<InvalidOperationException>(() => LeagueOf(Player, MondayNoon).GetAsync(withMonth: false));
            Assert.Equal(1, _cloud.JoinedIn(Week));
        }

        [Fact]
        public async Task A_join_whose_part_another_call_wrote_first_moves_to_the_next_part_after_a_pause()
        {
            _cloud.JoinThrough(Week, PartNumber.Of(0));
            _cloud.BeforeNextJoinWrite(part => _cloud.JoinThrough(Week, part));
            Count(Player, Wednesday, DailyEnd.Won, 4);
            var spread = new ScriptedPartSpread(PartNumber.Of(0));

            await LeagueOf(Player, spread: spread).GetAsync(withMonth: false);

            Assert.Equal(3, _cloud.JoinedIn(Week));
            Assert.Equal(new[] { 1 }, spread.Pauses);
            Assert.Contains("write join " + LeagueItems.OfPeriod(Week) + " part-1", _cloud.Calls);
            Assert.Equal(new LeagueGroup(Week, 0), Single(_cloud.RecordOf(Player).GroupIn(Week)));
        }

        [Fact]
        public async Task A_first_result_of_last_week_that_comes_on_its_last_call_day_joins_its_player_to_that_week_too()
        {
            InTheLeagueBefore(Player);
            Count(Player, LastSunday, DailyEnd.Won, 4);

            GetLeagueAnswer onMonday = await LeagueOf(Player, MondayNoon).GetAsync(withMonth: false);
            LeagueMember lastWeek = Single(_cloud.MembersOf(new LeagueGroup(LastWeek, 0)));
            GetLeagueAnswer onTuesday = await LeagueOf(Player, MondayNoon.AddHours(12)).GetAsync(withMonth: false);

            Assert.Equal("{\"week\":{\"state\":\"not-started\"},\"results\":[]}", Text(onMonday));
            Assert.Equal(new LeagueMember(Player, new LeagueEntry(Badges.Of(7, 7), Option.Some(LeagueBand.Second), new LeaguePoints(3))), lastWeek);
            Assert.Equal(1, _cloud.JoinedIn(LastWeek));
            Assert.EndsWith(
                "\"results\":[{\"kind\":\"weekly\",\"period\":\"2026-12-07\",\"place\":1,\"size\":1,\"points\":3,\"band\":\"first\"}]}",
                Text(onTuesday),
                StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_first_result_of_last_month_that_comes_on_the_first_joins_its_player_to_that_month_too()
        {
            InTheLeagueBefore(Player);
            Count(Player, Day("2026-12-31"), DailyEnd.Won, 4);
            DateTimeOffset newYear = new(2027, 1, 1, 0, 5, 0, TimeSpan.Zero);

            await LeagueOf(Player, newYear).GetAsync(withMonth: false);

            LeaguePeriod itsWeek = LeaguePeriod.Of(LeagueKind.Weekly, Day("2026-12-31"));
            Assert.Equal(new[] { itsWeek, Month }, _cloud.RecordOf(Player).Groups.Select(group => group.Period));
            Assert.All(new[] { itsWeek, Month }, period => Assert.Equal(new LeaguePoints(3), Single(_cloud.MembersOf(new LeagueGroup(period, 0))).Entry.Points));
        }

        [Fact]
        public async Task A_late_result_s_entry_is_written_before_the_record_and_its_arrival_counted_once()
        {
            InTheLeagueBefore(Player);
            Count(Player, LastSunday, DailyEnd.Won, 4);
            _cloud.BeforeNextRecordWrite(() => _cloud.ChangeRecord(Player, record => record.WithSign(Option.Some(PlayerSign.Snail))));

            await LeagueOf(Player, MondayNoon).GetAsync(withMonth: false);

            string entry = "write entry " + LeagueItems.OfGroup(new LeagueGroup(LastWeek, 0)) + " " + Player;
            string record = "write record " + Player;
            Assert.Equal(new[] { entry, record, entry, record }, _cloud.Calls.Where(call => call == entry || call == record));
            Assert.Equal(1, _cloud.JoinedIn(LastWeek));
            Assert.Equal(Badges.Of(7, 7, PlayerSign.Snail), Single(_cloud.MembersOf(new LeagueGroup(LastWeek, 0))).Entry.Badge);
        }

        [Fact]
        public async Task Once_last_week_s_places_are_final_nobody_joins_it_any_more()
        {
            InTheLeagueBefore(Player);
            Count(Player, LastSunday, DailyEnd.Won, 4);

            await LeagueOf(Player, MondayNoon.AddHours(12)).GetAsync(withMonth: false);

            Assert.Equal(0, _cloud.JoinedIn(LastWeek));
            Assert.False(_cloud.RecordOf(Player).GroupIn(LastWeek).HasValue);
        }

        [Fact]
        public async Task One_who_has_only_just_come_to_the_league_starts_with_this_week()
        {
            Count(Player, LastSunday, DailyEnd.Won, 4);
            Count(Player, Monday, DailyEnd.Won, 4);

            await LeagueOf(Player, MondayNoon).GetAsync(withMonth: false);
            await LeagueOf(Player, MondayNoon).GetAsync(withMonth: false);

            Assert.Equal(0, _cloud.JoinedIn(LastWeek));
            Assert.Equal(new[] { Week, Month }, _cloud.RecordOf(Player).Groups.Select(group => group.Period));
        }

        [Fact]
        public async Task One_who_left_last_week_s_group_is_not_put_back_into_it()
        {
            Count(Player, LastSunday, DailyEnd.Won, 4);
            await LeagueOf(Player, MondayNoon.AddHours(-20)).GetAsync(withMonth: false);
            await LeagueOf(Player, MondayNoon.AddHours(-20)).LeaveAsync();

            await LeagueOf(Player, MondayNoon).GetAsync(withMonth: false);

            Assert.Empty(_cloud.MembersOf(new LeagueGroup(LastWeek, 0)));
            Assert.Equal(1, _cloud.JoinedIn(LastWeek));
        }

        [Fact]
        public async Task Leaving_takes_the_player_s_entries_out_of_this_period_s_groups_and_coming_back_puts_them_in_the_same_ones()
        {
            Count(Player, Wednesday, DailyEnd.Won, 4);
            await LeagueOf(Player).GetAsync(withMonth: false);
            await LeagueOf(Player).LeaveAsync();

            Assert.Empty(_cloud.MembersOf(new LeagueGroup(Week, 0)));
            Assert.Empty(_cloud.MembersOf(new LeagueGroup(Month, 0)));
            Assert.Equal(2, _cloud.RecordOf(Player).Groups.Count);

            for (int index = 0; index < 30; index++)
            {
                Count(PlayerNumber(index), Wednesday, DailyEnd.Won, 4);
                await LeagueOf(PlayerNumber(index)).GetAsync(withMonth: false);
            }

            await LeagueOf(Player).GetAsync(withMonth: false);

            Assert.Contains(Player, _cloud.MembersOf(new LeagueGroup(Week, 0)).Select(member => member.Key));
            Assert.Equal(30, _cloud.MembersOf(new LeagueGroup(Week, 0)).Count);
            Assert.Single(_cloud.MembersOf(new LeagueGroup(Week, 1)));
            Assert.Equal(31, _cloud.JoinedIn(Week));
        }

        [Fact]
        public async Task Deleting_takes_the_player_s_entries_out_of_every_group_their_record_lists()
        {
            Count(Player, LastMonday, DailyEnd.Won, 4);
            await LeagueOf(Player, WednesdayNoon.AddDays(-9)).GetAsync(withMonth: false);
            Count(Player, Monday, DailyEnd.Won, 4);
            await LeagueOf(Player, MondayNoon).GetAsync(withMonth: false);

            await LeagueOf(Player, MondayNoon).DeleteEntriesAsync();

            LeagueGroup[] groups = { new(LastWeek, 0), new(Month, 0), new(Week, 0) };
            Assert.All(groups, group => Assert.Empty(_cloud.MembersOf(group)));
            Assert.Equal(groups.Select(group => "delete entry " + LeagueItems.OfGroup(group) + " " + Player), _cloud.Calls.Where(call => call.StartsWith("delete", StringComparison.Ordinal)));
        }

        [Theory]
        [InlineData("2026-12-14", 7, 18)]
        [InlineData("2026-12-20", 1, 12)]
        [InlineData("2026-12-01", 6, 31)]
        [InlineData("2026-12-31", 4, 1)]
        public async Task Days_left_count_today_to_the_end_of_the_week_and_of_the_month(string today, int weekLeft, int monthLeft)
        {
            Count(Player, Day(today), DailyEnd.Won, 4);

            GetLeagueAnswer answer = await LeagueOf(Player, Day(today).Start.AddHours(12)).GetAsync(withMonth: true);

            Assert.Equal(weekLeft, answer.Week.DaysLeft);
            Assert.Equal(monthLeft, answer.Month?.DaysLeft);
        }

        [Fact]
        public async Task A_week_s_points_are_its_best_5_days()
        {
            foreach (DailyDay day in new[] { Day("2026-12-14"), Day("2026-12-15"), Day("2026-12-16"), Day("2026-12-17"), Day("2026-12-18") })
            {
                Count(Player, day, DailyEnd.Won, 4);
            }

            Count(Player, Day("2026-12-19"), DailyEnd.Won, 5);

            await LeagueOf(Player, new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero)).GetAsync(withMonth: false);

            Assert.Equal(new LeaguePoints(15), Single(_cloud.MembersOf(new LeagueGroup(Week, 0))).Entry.Points);
            Assert.Equal(new LeaguePoints(17), Single(_cloud.MembersOf(new LeagueGroup(Month, 0))).Entry.Points);
        }

        private League LeagueOf(string player, DateTimeOffset? now = null, IPartSpread? spread = null, int name = 7) =>
            new(_cloud, player, new FixedTimeProvider(now ?? WednesdayNoon), spread ?? new ScriptedPartSpread(PartNumber.Of(0)), new LeagueNames(bound => name));

        /// <summary>The player has been in the league before: they were second in their group two weeks before, and have seen that.</summary>
        private void InTheLeagueBefore(string player) => _cloud.ChangeRecord(player, record => LeagueRecord.FromJson(JObject.Parse(
            "{\"v\":1,\"name\":[7,7],\"groups\":[],\"results\":["
            + "{\"kind\":\"weekly\",\"period\":\"2026-11-30\",\"place\":2,\"size\":30,\"points\":14,\"band\":\"second\",\"seen\":true}]}")));

        /// <summary>The player's counted attempt of the day, ended so, at the peak given against a par of 4.</summary>
        private void Count(string player, DailyDay day, DailyEnd end, int peak) =>
            _daily.ChangeRecord(player, record => record.Opening(day).Counting(day, new DailyResult(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(4)))));

        private static string PlayerNumber(int index) => "player-" + index.ToString("D2", CultureInfo.InvariantCulture);

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Text(GetLeagueAnswer answer) => JsonConvert.SerializeObject(answer);

        private static T Single<T>(IEnumerable<T> items) => Assert.Single(items);

        private static T Single<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");

        private static DailyDay Day(string key) => DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is no day.");
    }
}
