using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using CoveredLotCloud.Check;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The live check's Daily Lot steps and the bots' run (docs/daily-lot-server.md sections 3 and 4), offline on a Cloud
    /// Save kept in memory. Each answer the live check expects from the server is the one the module's own code gives,
    /// read from the reply as the phone reads it, the win sent twice at once included; each planner bot's run is a finished
    /// attempt that the module counts at the result its judgement gives; the records break off on a served par that is not
    /// the par path's peak; a failure's line never shows a board's text or a body that is not JSON, and a refused call's
    /// line shows only its status and error code; each access probe names only the game data, writes only an id the game
    /// never reads and deletes only a key; and the run's options are read as the usage gives them.
    /// </summary>
    public sealed class DailyLiveCheckTests
    {
        private const string First = "first-player-of-the-test";
        private const string Second = "second-player-of-the-test";

        /// <summary>Noon of the test's today, in UTC.</summary>
        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

        private static readonly DailyDay TwoDaysAgo = Day("2026-12-15");
        private static readonly DailyDay Today = Day("2026-12-17");
        private static readonly DailyDay Tomorrow = Day("2026-12-18");

        private readonly MemoryDailyCloud _cloud = new();

        [Fact]
        public async Task The_first_player_s_steps_get_the_answers_the_live_check_expects()
        {
            PoolTheBoardFrom(TwoDaysAgo, through: Tomorrow);
            ServedBoard board = Opened(await OpenAsync(First));
            DailyRecords records = DailyRecords.Of(board);
            Assert.Equal(Today.Key, board.Day);

            Reply[] answers = await SendTwiceAtOnceAsync(First, records.Won);
            Assert.Single(answers, answer => DailyReplies.CountedIn(answer).TryGet(out DailyRecordAnswer.Counted? counted)
                && DailyResults.Same(counted.Result, records.Win) && DailyReplies.CountsTheWin(counted.Figures, records.Win));
            Assert.Single(answers, answer => DailyReplies.IsRefusedAs(answer, DailyRefusal.AlreadyCounted));
            Assert.True(DailyReplies.IsRefusedAs(await SubmitAsync(First, records.Won), DailyRefusal.AlreadyCounted));
            JObject counted = PlayerDaily.None.Opening(Today).Counting(Today, records.Win).ToJson();
            Assert.True(JToken.DeepEquals(counted, _cloud.RecordOf(First).ToJson()));

            Reply again = await OpenAsync(First);
            Assert.True(DailyReplies.CountedDayIn(again).TryGet(out DailyAnswer.Counted? served), again.Describe());
            Assert.True(DailyReplies.SameBoard(served.Board, board));
            Assert.True(DailyResults.Same(served.Result, records.Win));
            Assert.True(DailyReplies.CountsTheWin(served.Figures, records.Win));

            Assert.True(DailyReplies.IsRefusedAs(await SubmitAsync(First, records.InCampaign), DailyRefusal.NotDaily));
            Assert.True(DailyReplies.IsRefusedAs(await SubmitAsync(First, records.ChangedFingerprint), DailyRefusal.UnknownBoard));
            Assert.True(DailyReplies.IsRefusedAs(await SubmitAsync(First, records.ForTomorrow), DailyRefusal.UnknownBoard));
            Assert.True(DailyReplies.IsRefusedAs(await SubmitAsync(First, records.TooOld), DailyRefusal.TooLate));
            Assert.True(JToken.DeepEquals(counted, _cloud.RecordOf(First).ToJson()));
            Assert.Equal((1, 1, 0, 0), Counts(_cloud.FiguresOn(Today)));
        }

        [Fact]
        public async Task The_second_player_s_steps_get_the_answers_the_live_check_expects()
        {
            PoolTheBoardFrom(TwoDaysAgo, through: Tomorrow);
            ServedBoard board = Opened(await OpenAsync(First));
            DailyRecords records = DailyRecords.Of(board);

            Assert.True(DailyReplies.IsRefusedAs(await SubmitAsync(Second, records.Won), DailyRefusal.NotOpened));
            Assert.True(DailyReplies.SameBoard(board, Opened(await OpenAsync(Second))));
            Assert.True(DailyReplies.IsRefusedAs(await SubmitAsync(Second, records.CutShort), DailyRefusal.NotFinished));
            Assert.True(DailyReplies.IsRefusedAs(await SubmitAsync(Second, records.WithASpare), DailyRefusal.InvalidReplay));
            Assert.True(JToken.DeepEquals(PlayerDaily.None.Opening(Today).ToJson(), _cloud.RecordOf(Second).ToJson()));
            Assert.Equal((2, 0, 0, 0), Counts(_cloud.FiguresOn(Today)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public async Task Each_planner_bot_s_run_is_counted_at_the_result_the_module_s_judgement_gives(int level)
        {
            _cloud.Pool(Today, PoolBoards.Board(level));
            const int Bots = 4;
            var ends = new List<DailyEnd>();
            for (int run = 0; run < Bots; run++)
            {
                string player = "bot-of-the-test-" + run.ToString(System.Globalization.CultureInfo.InvariantCulture);
                ServedBoard served = Opened(await OpenAsync(player));
                var board = BotBoard.Of(served.Level, DailyRecords.Loaded(served));
                string record = DailyRecords.Played(served, board.MovesOf(run % 2 == 0 ? PlannerBot.Planner3 : PlannerBot.Planner1, run));
                DailyResult judged = board.ResultOf(record);

                Reply answer = await SubmitAsync(player, record);

                Assert.True(DailyReplies.CountedIn(answer).TryGet(out DailyRecordAnswer.Counted? counted), answer.Describe());
                Assert.True(DailyResults.Same(judged, counted.Result));
                ends.Add(judged.End);
            }

            Assert.Equal(
                (Bots, ends.Count(end => end == DailyEnd.Won), ends.Count(end => end == DailyEnd.Failed), 0),
                Counts(_cloud.FiguresOn(Today)));
        }

        [Fact]
        public void The_records_break_off_when_the_served_par_is_not_the_peak_of_the_board_s_par_path()
        {
            PoolBoard listed = PoolBoards.Board(0);
            int par = listed.Par.Bays.Value;
            Assert.True(par > 1);
            PoolBoard misjudged = PoolBoard.Of(listed.Text, PoolBoards.Par(par - 1));

            ServedBoard served = Opened(Answer(GetDailyAnswer.Open(Today, misjudged)));

            _ = Assert.Throws<CheckBrokeOffException>(() => DailyRecords.Of(served));
            _ = Assert.Throws<CheckBrokeOffException>(() => BotBoard.Of(served.Level, DailyRecords.Loaded(served)));
        }

        [Fact]
        public void A_failure_s_line_shows_no_board_s_text_and_no_body_that_is_not_json()
        {
            PoolBoard board = PoolBoards.Board(0);
            string par = board.Par.Bays.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal(
                "200 {\"output\":{\"state\":\"open\",\"day\":\"2026-12-17\",\"text\":\"<board>\",\"par\":" + par + "}}",
                Answer(GetDailyAnswer.Open(Today, board)).Describe());
            Assert.Equal("200 {\"text\":\"<board>\",\"rest\":1}", new Reply(HttpStatusCode.OK, "{\"text\":\"" + new string('x', 400) + "\",\"rest\":1}").Describe());
            Assert.Equal("502 (12 characters, not JSON)", new Reply(HttpStatusCode.BadGateway, "<html></html").Describe());
            Assert.Equal("204 (no body)", new Reply(HttpStatusCode.NoContent, "").Describe());
            Assert.Equal(4 + 300 + 3, new Reply(HttpStatusCode.OK, "{\"long\":\"" + new string('x', 400) + "\"}").Describe().Length);
        }

        [Fact]
        public void A_refused_call_s_line_shows_only_its_status_and_error_code()
        {
            const string Denied = "{\"title\":\"Forbidden\",\"detail\":\"Access has been restricted\",\"code\":56,\"status\":403}";

            Assert.Equal("403, code 56", new Reply(HttpStatusCode.Forbidden, Denied).StatusAndCode());
            Assert.Equal("401", new Reply(HttpStatusCode.Unauthorized, "").StatusAndCode());
            Assert.Equal("403", new Reply(HttpStatusCode.Forbidden, "{\"code\":\"56\"}").StatusAndCode());
            Assert.Equal("200", new Reply(HttpStatusCode.OK, "{\"results\":[{\"key\":\"2026-12-17\"}]}").StatusAndCode());
        }

        [Fact]
        public void The_access_probes_name_only_game_data_write_only_an_unused_id_and_delete_only_a_key()
        {
            IReadOnlyList<GameDataProbe> probes = GameDataProbes.For(Today);
            string unused = "custom/" + GameDataProbes.UnusedCustomId + "/";

            Assert.DoesNotContain(GameDataProbes.UnusedCustomId, new[] { DailyPoolItem.CustomId, FiguresParts.CustomIdOf(Today), PlayerDaily.Key, BestStars.Key, LeagueRecord.Key });
            Assert.False(GameDataProbes.UnusedCustomId.StartsWith(LeagueItems.Start, StringComparison.Ordinal));
            Assert.All(probes, probe => Assert.StartsWith("custom", probe.Path, StringComparison.Ordinal));
            Assert.All(probes.Where(probe => probe.Kind == ProbeKind.Write), probe => Assert.StartsWith(unused, probe.Path, StringComparison.Ordinal));
            Assert.All(probes.Where(probe => probe.Kind == ProbeKind.Read), probe => Assert.DoesNotContain(GameDataProbes.UnusedCustomId, probe.Path, StringComparison.Ordinal));
            Assert.All(probes.Where(probe => probe.Method == HttpMethod.Delete), probe => Assert.Matches("^custom/[a-z-]+/private/items/[a-z]+\\?writeLock=0{32}$", probe.Path));
            Assert.All(probes.Where(probe => probe.Body is not null && probe.Kind == ProbeKind.Write),
                probe => Assert.Contains("\"writeLock\":\"00000000000000000000000000000000\"", probe.Body!.ToString(Formatting.None), StringComparison.Ordinal));
            var named = new[]
            {
                (DailyPoolItem.CustomId, "2026-12-17"),
                ("test-daily-figures-2026-12", "2026-12-17_0"),
                ("test-league-week-2026-12-14", "part-0"),
                ("test-league-month-2026-12", "part-0"),
                ("test-league-week-2026-12-14-g0000", "probe"),
                ("test-duel-pool-0000", "slot-0"),
                ("test-duel-pool-count", "made"),
                ("test-deletions", "probe"),
            };
            foreach ((string id, string key) in named)
            {
                Assert.Contains(probes, probe => probe.Path == "custom/" + id + "/items?keys=" + key && probe.Refusal == ProbeRefusal.AccessRule);
                Assert.Contains(probes, probe => probe.Path == "custom/" + id + "/keys" && probe.Refusal == ProbeRefusal.AccessRule);
                Assert.Contains(probes, probe => probe.Path == "custom/" + id + "/private/items?keys=" + key);
                Assert.Contains(probes, probe => probe.Path == "custom/" + id + "/private/keys");
                Assert.Contains(probes, probe => probe.Path == "custom/" + id + "/all/item-request" && probe.Method == HttpMethod.Post);
            }

            Assert.Equal(probes.Count, probes.Select(probe => probe.What).Distinct().Count());
        }

        [Fact]
        public void The_duel_steps_probes_read_a_duel_s_board_a_code_s_duel_and_the_player_s_own_duel_record_and_write_nothing()
        {
            DuelId duel = DuelId.Parse("0123456789abcdef0123456789abcdef").TryGet(out DuelId? parsed) ? parsed : throw new XunitException("No duel's id.");
            FriendCode code = FriendCode.Parse("7KQ4MXT9").TryGet(out FriendCode? read) ? read : throw new XunitException("No friend duel's code.");

            IReadOnlyList<GameDataProbe> ofDuel = GameDataProbes.OfDuel(duel);
            IReadOnlyList<GameDataProbe> ofCode = GameDataProbes.OfCode(code);
            IReadOnlyList<GameDataProbe> own = GameDataProbes.OfOwnDuelRecord(First);

            Assert.Equal(5, ofDuel.Count);
            Assert.All(ofDuel, probe => Assert.Equal(ProbeKind.Read, probe.Kind));
            Assert.All(ofDuel, probe => Assert.StartsWith("custom/test-duel-0123456789abcdef0123456789abcdef/", probe.Path, StringComparison.Ordinal));
            Assert.Contains(ofDuel, probe => probe.Path.EndsWith("items?keys=board", StringComparison.Ordinal) && probe.Refusal == ProbeRefusal.AccessRule);
            Assert.Equal(ofDuel.Select(probe => (probe.Kind, probe.Method, probe.Refusal)), ofCode.Select(probe => (probe.Kind, probe.Method, probe.Refusal)));
            Assert.All(ofCode, probe => Assert.StartsWith("custom/test-duel-code-7KQ4MXT9/", probe.Path, StringComparison.Ordinal));
            Assert.Contains(ofCode, probe => probe.Path.EndsWith("items?keys=duel", StringComparison.Ordinal) && probe.Refusal == ProbeRefusal.AccessRule);
            Assert.Equal(ofDuel.Select(probe => (probe.Kind, probe.Method, probe.Refusal)), own.Select(probe => (probe.Kind, probe.Method, probe.Refusal)));
            Assert.All(own, probe => Assert.StartsWith("custom/test-duel-player-" + First + "/", probe.Path, StringComparison.Ordinal));
            Assert.Contains(own, probe => probe.Path.EndsWith("items?keys=record", StringComparison.Ordinal) && probe.Refusal == ProbeRefusal.AccessRule);
        }

        [Fact]
        public void The_options_give_the_live_check_or_the_run_the_usage_names()
        {
            CheckOptions live = Parsed("--project-id", "the-project", "--player-file", "the-file", "--item-file", "the-items");
            CheckOptions bots = Parsed("--bots", "20", "--item-file", "the-items", "--player-file", "the-file", "--project-id", "the-project");

            Assert.Equal(("the-project", "the-file", "the-items"), (live.ProjectId, live.PlayerFile, live.ItemFile));
            _ = Assert.IsType<CheckRun.Live>(live.Run);
            Assert.Equal(("the-project", "the-file", "the-items"), (bots.ProjectId, bots.PlayerFile, bots.ItemFile));
            Assert.Equal(new CheckRun.Bots(20, Option.None<string>()), bots.Run);
            Assert.Equal(new CheckRun.Bots(CheckOptions.FewestBots, Option.None<string>()), ParsedWithItsFiles("--bots", "2").Run);
            Assert.Equal(new CheckRun.Bots(CheckOptions.MostBots, Option.None<string>()), ParsedWithItsFiles("--bots", "100").Run);
            Assert.Equal(new CheckRun.Bots(31, Option.Some("the-close")), ParsedWithItsFiles("--close-file", "the-close", "--bots", "31").Run);
            Assert.Equal(new CheckRun.LeagueClose("the-close"), ParsedWithItsFiles("--league-close", "the-close").Run);
            _ = Assert.IsType<CheckRun.Duels>(ParsedWithItsFiles("--only", "duels").Run);
            _ = Assert.IsType<CheckRun.PlayersModule>(ParsedWithItsFiles("--only", "players-module").Run);
            Assert.Equal(new CheckRun.DuelBots(CheckOptions.FewestBots), ParsedWithItsFiles("--duel-bots", "2").Run);
            Assert.Equal(new CheckRun.DuelBots(CheckOptions.MostBots), ParsedWithItsFiles("--duel-bots", "100").Run);
            Assert.Equal(new CheckRun.FriendDuels(1), ParsedWithItsFiles("--friend-duels", "1").Run);
            Assert.Equal(new CheckRun.FriendDuels(CheckOptions.MostFriendDuels), ParsedWithItsFiles("--friend-duels", "99").Run);
        }

        [Theory]
        [InlineData]
        [InlineData("--project-id", "p", "--player-file", "f")]
        [InlineData("--project-id", "p", "--item-file", "i")]
        [InlineData("--player-file", "f", "--item-file", "i")]
        [InlineData("--project-id", "p", "--player-file", "f", "--item-file")]
        [InlineData("--project-id", "", "--player-file", "f", "--item-file", "i")]
        [InlineData("--project-id", "p", "--player-file", "f", "--item-file", "")]
        [InlineData("--project", "p", "--player-file", "f", "--item-file", "i")]
        public void Options_without_the_project_and_both_files_are_refused(params string[] arguments) =>
            Assert.False(CheckOptions.Parse(arguments).HasValue);

        [Theory]
        [InlineData("--project-id", "q")]
        [InlineData("--item-file", "j")]
        [InlineData("--other", "o")]
        [InlineData("--bots", "1")]
        [InlineData("--bots", "101")]
        [InlineData("--bots", "+5")]
        [InlineData("--bots", " 5")]
        [InlineData("--bots", "0x14")]
        [InlineData("--bots", "-3")]
        [InlineData("--bots", "5", "--bots", "6")]
        [InlineData("--close-file", "c")]
        [InlineData("--bots", "5", "--close-file", "")]
        [InlineData("--league-close", "c", "--bots", "5")]
        [InlineData("--league-close", "c", "--close-file", "c")]
        [InlineData("--league-close", "c", "--league-close", "d")]
        [InlineData("--only", "league")]
        [InlineData("--only")]
        [InlineData("--only", "duels", "--bots", "5")]
        [InlineData("--only", "duels", "--close-file", "c")]
        [InlineData("--only", "duels", "--league-close", "c")]
        [InlineData("--duel-bots", "1")]
        [InlineData("--duel-bots", "101")]
        [InlineData("--duel-bots", "5", "--bots", "5")]
        [InlineData("--duel-bots", "5", "--close-file", "c")]
        [InlineData("--duel-bots", "5", "--only", "duels")]
        [InlineData("--friend-duels", "0")]
        [InlineData("--friend-duels", "100")]
        [InlineData("--friend-duels", "5", "--duel-bots", "5")]
        [InlineData("--friend-duels", "5", "--league-close", "c")]
        public void Options_the_usage_does_not_give_beside_the_project_and_both_files_are_refused(params string[] arguments) =>
            Assert.False(CheckOptions.Parse(WithItsFiles(arguments)).HasValue);

        private static CheckOptions ParsedWithItsFiles(params string[] arguments) => Parsed(WithItsFiles(arguments));

        /// <summary>The arguments after a project and both files, which every run takes.</summary>
        private static string[] WithItsFiles(IEnumerable<string> arguments) =>
            new[] { "--project-id", "p", "--player-file", "f", "--item-file", "i" }.Concat(arguments).ToArray();

        private static CheckOptions Parsed(params string[] arguments) =>
            CheckOptions.Parse(arguments).TryGet(out CheckOptions? options) ? options : throw new XunitException("The options are refused.");

        /// <summary>Puts the same board into the pool for each day from the first through the last, as the test's whole pool.</summary>
        private void PoolTheBoardFrom(DailyDay first, DailyDay through)
        {
            PoolBoard board = PoolBoards.Board(0);
            for (DailyDay day = first; day <= through; day = day.Plus(1))
            {
                _cloud.Pool(day, board);
            }
        }

        /// <summary>
        /// The record sent twice at once by the player: the second call counts it between the first call's read of the
        /// player's record and its write, as two calls that reach the server together can.
        /// </summary>
        private async Task<Reply[]> SendTwiceAtOnceAsync(string player, string record)
        {
            Task<Reply>? second = null;
            _cloud.BeforeNextRecordWrite(() => second = SubmitAsync(player, record));
            Reply first = await SubmitAsync(player, record);
            Assert.NotNull(second);
            return new[] { first, await second };
        }

        private async Task<Reply> OpenAsync(string player) => Answer(await LotOf(player).OpenAsync());

        private async Task<Reply> SubmitAsync(string player, string record) => Answer(await LotOf(player).SubmitAsync(record));

        private DailyLot LotOf(string player) => new(_cloud.StoreOf(player), new FixedTimeProvider(Noon), new ScriptedPartSpread(PartNumber.Of(0)));

        /// <summary>The module's answer as Cloud Code's reply carries it.</summary>
        private static Reply Answer(object answer) => new(HttpStatusCode.OK, "{\"output\":" + JsonConvert.SerializeObject(answer) + "}");

        private static ServedBoard Opened(Reply reply) =>
            DailyReplies.OpenIn(reply).TryGet(out ServedBoard? board) ? board : throw new XunitException("GetDaily opened no board: " + reply.Describe());

        private static (int Opened, int Won, int Failed, int Conceded) Counts(DailyFigures figures) =>
            (figures.Opened, figures.Won, figures.Failed, figures.Conceded);

        private static DailyDay Day(string key) => DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is no day.");
    }
}
