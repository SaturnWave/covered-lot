using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using CoveredLotCloud.Check;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The league's live check, its bots and the week's close as the check meets them (docs/league-server.md section 8),
    /// offline: what the check expects of GetLeague's answers holds for the module's own answers on a Cloud Save kept in
    /// memory, each thing it finds wrong is found, the close file keeps exactly what the close needs, and the result a
    /// kept bot's standings give it at the end of the bots' run is the one the module's own close gives it.
    /// </summary>
    public sealed class LeagueLiveCheckTests
    {
        /// <summary>A Saturday of the week of 14 December 2026, two days before the week's end.</summary>
        private static readonly DailyDay Saturday = DailyDayTests.Day("2026-12-19");

        private static readonly DateTimeOffset SaturdayNoon = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

        /// <summary>Half an hour after the week's results are final, on Tuesday 22 December at 00:00 UTC.</summary>
        private static readonly DateTimeOffset TuesdayEarly = new(2026, 12, 22, 0, 30, 0, TimeSpan.Zero);

        private static readonly LeaguePeriod Week = LeaguePeriod.Of(LeagueKind.Weekly, Saturday);
        private static readonly LeaguePeriod December = LeaguePeriod.Of(LeagueKind.Monthly, Saturday);
        private static readonly LeaguePoints AtPar = new(3);
        private static readonly LeaguePoints OneOverPar = new(2);

        private readonly MemoryDailyCloud _daily = new();
        private readonly MemoryLeagueCloud _cloud;
        private int _draws;

        public LeagueLiveCheckTests() => _cloud = new MemoryLeagueCloud(_daily);

        [Fact]
        public async Task The_module_s_answers_hold_what_the_league_s_steps_expect_a_shared_place_included()
        {
            await JoinAsync("player-a", peak: 4);
            await JoinAsync("player-b", peak: 4);
            await JoinAsync("player-c", peak: 5);

            LeagueAnswer first = await AnswerOfAsync("player-a", withMonth: true);
            LeagueAnswer third = await AnswerOfAsync("player-c", withMonth: true);
            LeagueAnswer weekOnly = await AnswerOfAsync("player-a", withMonth: false);

            Assert.Empty(LeagueReplies.ProblemsOf(first.Week, Week, Saturday, AtPar));
            Assert.Empty(LeagueReplies.ProblemsOf(Single(first.Month), December, Saturday, AtPar));
            Assert.Empty(LeagueReplies.ProblemsOf(third.Week, Week, Saturday, OneOverPar));
            Assert.Equal(new[] { 1, 1, 3 }, LeagueReplies.RowsOf(first.Week).Select(row => row.Place.Value));
            Assert.True(LeagueReplies.SameRows(first.Week, third.Week));
            Assert.True(LeagueReplies.HoldsBadge(first.Week, Single(LeagueReplies.OwnRowIn(third.Week)).Badge));
            Assert.Empty(first.Results);
            Assert.False(weekOnly.Month.HasValue);
        }

        [Fact]
        public async Task A_sign_a_member_chose_makes_another_badge_of_the_same_name_and_other_rows_until_both_have_called_again()
        {
            await JoinAsync("player-a", peak: 4);
            await JoinAsync("player-b", peak: 5);
            LeagueAnswer before = await AnswerOfAsync("player-a", withMonth: false);
            PlayerBadge plain = Single(LeagueReplies.OwnRowIn(before.Week)).Badge;
            var signed = new PlayerBadge(plain.Name, Option.Some(PlayerSign.Moon));
            _cloud.ChangeRecord("player-a", record => record.WithSign(signed.Sign));

            LeagueAnswer after = await AnswerOfAsync("player-a", withMonth: false);
            LeagueAnswer other = await AnswerOfAsync("player-b", withMonth: false);

            Assert.Equal((true, false), (LeagueReplies.HoldsBadge(before.Week, plain), LeagueReplies.HoldsBadge(before.Week, signed)));
            Assert.Equal((false, true), (LeagueReplies.HoldsBadge(other.Week, plain), LeagueReplies.HoldsBadge(other.Week, signed)));
            Assert.True(LeagueReplies.HoldsName(other.Week, plain.Name));
            Assert.False(LeagueReplies.SameRows(before.Week, other.Week));
            Assert.True(LeagueReplies.SameRows(after.Week, other.Week));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task A_player_with_no_counted_daily_is_answered_that_neither_table_has_started(bool withMonth)
        {
            LeagueAnswer answer = await AnswerOfAsync("player-a", withMonth);

            Assert.True(LeagueReplies.IsNotStarted(answer, withMonth));
            Assert.False(LeagueReplies.IsNotStarted(answer, !withMonth));
            Assert.Equal(new[] { "the table has not started" }, LeagueReplies.ProblemsOf(answer.Week, Week, Saturday, AtPar));
        }

        [Fact]
        public async Task A_table_of_another_period_another_day_s_days_left_or_other_points_is_found_wrong()
        {
            await JoinAsync("player-a", peak: 4);
            LeagueAnswer answer = await AnswerOfAsync("player-a", withMonth: false);

            Assert.Equal(
                new[] { "its period is 2026-12-14, not 2026-12-21", "2 days are left in it, not 9" },
                LeagueReplies.ProblemsOf(answer.Week, Week.Following(), Saturday, AtPar));
            Assert.Equal(new[] { "2 days are left in it, not 3" }, LeagueReplies.ProblemsOf(answer.Week, Week, Saturday.Plus(-1), AtPar));
            Assert.Equal(new[] { "the player's row has 3 points, not 2" }, LeagueReplies.ProblemsOf(answer.Week, Week, Saturday, OneOverPar));
        }

        [Fact]
        public async Task Only_a_reply_of_200_that_the_phone_reads_gives_an_answer()
        {
            await JoinAsync("player-a", peak: 4);
            string text = JsonConvert.SerializeObject(await LeagueOf("player-a", SaturdayNoon).GetAsync(withMonth: false));

            Assert.True(LeagueReplies.AnswerIn(new Reply(HttpStatusCode.OK, "{\"output\":" + text + "}")).HasValue);
            Assert.False(LeagueReplies.AnswerIn(new Reply(HttpStatusCode.InternalServerError, "{\"output\":" + text + "}")).HasValue);
            Assert.False(LeagueReplies.AnswerIn(new Reply(HttpStatusCode.OK, "{\"output\":" + text.Replace("\"rows\"", "\"lines\"", StringComparison.Ordinal) + "}")).HasValue);
        }

        [Fact]
        public async Task A_kept_bot_s_result_at_the_end_of_the_run_is_the_one_the_week_s_close_gives_it()
        {
            int[] peaks = Enumerable.Range(0, 31).Select(index => 4 + (index % 3)).ToArray();
            for (int index = 0; index < peaks.Length; index++)
            {
                await JoinAsync(PlayerNumber(index), peaks[index]);
            }

            var expected = new List<LeagueResult>();
            for (int index = 0; index < peaks.Length; index++)
            {
                LeagueAnswer answer = await AnswerOfAsync(PlayerNumber(index), withMonth: false);
                expected.Add(LeagueBots.ResultAtTheEnd(Assert.IsType<LeagueTable.Standings>(answer.Week)));
            }

            var given = new List<LeagueResult>();
            for (int index = 0; index < peaks.Length; index++)
            {
                LeagueAnswer answer = Single(LeagueReplies.AnswerIn(Answer(await LeagueOf(PlayerNumber(index), TuesdayEarly).GetAsync(withMonth: false))));
                given.Add(Assert.Single(answer.Results));
            }

            Assert.All(expected.Zip(given), pair => Assert.True(LeagueCloseCheck.Same(pair.First, pair.Second), LeagueCloseCheck.Describe(pair.Second)));
            Assert.Equal(new[] { 30, 1 }, expected.GroupBy(result => result.Size).Select(group => group.Key));
            Assert.Equal("place 1 of 1, 3 points, first", LeagueCloseCheck.Describe(expected[30]));
            Assert.Equal("place 21 of 30, 1 points, twenty-first-on", LeagueCloseCheck.Describe(expected[2]));
        }

        [Fact]
        public void A_rush_can_add_one_player_fewer_than_the_join_count_s_parts_to_a_group()
        {
            Assert.Equal(37, LeagueBots.MostAfterARush(LeagueKind.Weekly));
            Assert.Equal(107, LeagueBots.MostAfterARush(LeagueKind.Monthly));
        }

        [Fact]
        public void The_close_file_reads_back_what_it_wrote_and_a_sign_in_s_new_session_token_takes_the_old_one_s_place()
        {
            var kept = new KeptPlayers(Week, new[]
            {
                new KeptPlayer("id-a", "session-a", WeekResult(1, 31, 3, LeagueBand.First)),
                new KeptPlayer("id-b", "session-b", WeekResult(3, 31, 2, LeagueBand.Third)),
            });

            string written = kept.ToJson().ToString(Formatting.None);
            KeptPlayers read = KeptPlayers.FromJson(JToken.Parse(written));

            Assert.Equal(
                "{\"v\":1,\"week\":\"2026-12-14\",\"players\":["
                + "{\"id\":\"id-a\",\"session\":\"session-a\",\"place\":1,\"size\":31,\"points\":3,\"band\":\"first\"},"
                + "{\"id\":\"id-b\",\"session\":\"session-b\",\"place\":3,\"size\":31,\"points\":2,\"band\":\"third\"}]}",
                written);
            Assert.Equal(written, read.ToJson().ToString(Formatting.None));
            Assert.Equal(Week, read.Week);
            Assert.Equal(new[] { "session-a", "session-c" }, kept.WithSession("id-b", "session-c").Players.Select(player => player.Session));
        }

        [Theory]
        [InlineData("{\"v\":2,\"week\":\"2026-12-14\",\"players\":[P]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-15\",\"players\":[P]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12\",\"players\":[P]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\"}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[P],\"more\":1}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[P,P]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[{\"id\":\"a\",\"session\":\"s\",\"place\":0,\"size\":31,\"points\":3,\"band\":\"first\"}]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[{\"id\":\"a\",\"session\":\"s\",\"place\":3,\"size\":2,\"points\":3,\"band\":\"third\"}]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[{\"id\":\"a\",\"session\":\"s\",\"place\":3,\"size\":31,\"points\":3,\"band\":\"first\"}]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[{\"id\":\"a\",\"session\":\"s\",\"place\":1,\"size\":31,\"points\":16,\"band\":\"first\"}]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[{\"id\":\"a\",\"session\":\"\",\"place\":1,\"size\":31,\"points\":3,\"band\":\"first\"}]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[{\"id\":\"a\",\"session\":\"s\",\"place\":\"1\",\"size\":31,\"points\":3,\"band\":\"first\"}]}")]
        [InlineData("{\"v\":1,\"week\":\"2026-12-14\",\"players\":[{\"id\":\"a\",\"session\":\"s\",\"place\":1,\"size\":31,\"points\":3}]}")]
        [InlineData("[]")]
        public void A_close_file_of_any_other_shape_is_refused(string stored)
        {
            string player = "{\"id\":\"a\",\"session\":\"s\",\"place\":1,\"size\":31,\"points\":3,\"band\":\"first\"}";

            Assert.Throws<FormatException>(() => KeptPlayers.FromJson(JToken.Parse(stored.Replace("P", player, StringComparison.Ordinal))));
        }

        /// <summary>
        /// The player's counted daily on Saturday 19 December, won at the peak given against a par of 4, and their league
        /// call that day, which joins this week's group and December's.
        /// </summary>
        private async Task JoinAsync(string player, int peak)
        {
            _daily.ChangeRecord(player, record => record.Opening(Saturday).Counting(
                Saturday, new DailyResult(DailyEnd.Won, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(4)))));
            await LeagueOf(player, SaturdayNoon).GetAsync(withMonth: true);
        }

        /// <summary>The player's GetLeague on Saturday noon as the check reads it, through a reply of 200 from Cloud Code.</summary>
        private async Task<LeagueAnswer> AnswerOfAsync(string player, bool withMonth) =>
            Single(LeagueReplies.AnswerIn(Answer(await LeagueOf(player, SaturdayNoon).GetAsync(withMonth))));

        /// <summary>The player's league at the time, each name drawn its own, so that no two players share one.</summary>
        private League LeagueOf(string player, DateTimeOffset now) =>
            new(_cloud, player, new FixedTimeProvider(now), new ScriptedPartSpread(PartNumber.Of(0)), new LeagueNames(bound => _draws++ % bound));

        private static LeagueResult WeekResult(int place, int size, int points, LeagueBand band) =>
            new(LeagueKind.Weekly, Week.Key, new LeaguePlace(place), size, new LeaguePoints(points), band);

        private static Reply Answer(GetLeagueAnswer answer) => new(HttpStatusCode.OK, "{\"output\":" + JsonConvert.SerializeObject(answer) + "}");

        private static string PlayerNumber(int index) => "player-" + index.ToString("D2", CultureInfo.InvariantCulture);

        private static T Single<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");
    }
}
