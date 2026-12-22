using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using CoveredLotCloud.Check;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duel bots' run and the friend duels' run of the check program (docs/duel-server.md section 12), offline: every call
    /// goes through the program's own HTTP calls to the module's own code, on a Cloud Save and a pool kept in memory. A sound
    /// server gives no fault, whether the bots' calls come one after another or take turns read by read, and the deletion after
    /// the run leaves nothing of the players; a server that gives a wrong answer breaks the run off at that answer, with the
    /// bot and the fault named; and a deletion that fails is asked for again.
    /// </summary>
    public sealed class DuelBotsRunTests : DuelServerTests, IDisposable
    {
        private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("covered-lot-duel-bots-");
        private readonly UnityStandIn _unity;
        private readonly HttpClient _http;
        private readonly UgsRest _ugs;
        private readonly TestPlayers _players;
        private readonly CheckReport _report;
        private int _seconds;

        public DuelBotsRunTests()
        {
            Pool = new MemoryDuelPool();
            Pool.Fill(PoolBoards.Boards(40));
            _unity = new UnityStandIn(AnswerAsync);
            _http = new HttpClient(_unity);
            _ugs = new UgsRest(_http, "the-project");
            _players = new TestPlayers(_ugs, FileOf("players"));
            _report = new CheckReport(_players);
        }

        /// <summary>What a server can get wrong in an answer, each seeded into one answer of a run of four bots.</summary>
        public enum Fault
        {
            ResultGivenTwice,
            ResultOfABotMetBefore,
            BoardGivenTwice,
            FullWithNothingWaiting,
            AttemptRefused,
            AttemptCountedAtAnotherPeak,
            ReplayOfAnotherRecord,
            AttemptStillOpen,
            WaitingResultLost,
            EndedDuelLost,
            EndNotNew,
            RatingChangeLost,
            RatingBoardWithAnotherRating,
            RecordsOfAnotherDuel,
            CallFailed,
        }

        public void Dispose()
        {
            _http.Dispose();
            _folder.Delete(recursive: true);
        }

        [Fact]
        public async Task Bots_whose_calls_come_one_after_another_find_a_sound_server_and_leave_nothing_of_theirs()
        {
            await RunBotsAsync(5);

            Assert.Empty(_report.Failures);
            Assert.Equal(40 - Cloud.Duels.Count, Pool.Slots.Count);
            Assert.Contains(Cloud.Duels, duel => Cloud.StateOf(duel).Progress is DuelProgress.Ended);
            await AssertDeletedAsync(Cloud.Duels.Count);
        }

        [Fact]
        public Task Bots_whose_calls_take_turns_find_a_sound_server_and_leave_nothing_of_theirs() => CallTurns.RunAsync(async () =>
        {
            Cloud.Turns.Take();
            Pool.Turns.Take();

            await RunBotsAsync(8);

            Assert.Empty(_report.Failures);
            Assert.Equal(40 - Cloud.Duels.Count, Pool.Slots.Count);
            Assert.Contains(Cloud.Duels, duel => Cloud.StateOf(duel).Progress is DuelProgress.Ended);
            await AssertDeletedAsync(Cloud.Duels.Count);
        });

        [Theory]
        [InlineData(Fault.ResultGivenTwice, "takes duel 00000000..., which bot 0 (Planner3, test player 0001...) took")]
        [InlineData(Fault.ResultOfABotMetBefore, ", which it has met")]
        [InlineData(Fault.BoardGivenTwice, "bot 1 (Planner1, test player 0002...) opens duel 00000000... with a board another duel has")]
        [InlineData(Fault.FullWithNothingWaiting, "bot 0 (Planner3, test player 0001...) is told that three of its results wait, and 0 do")]
        [InlineData(Fault.AttemptRefused, "sent its attempt at duel 00000000..., which it opened, and it was refused as too-late")]
        [InlineData(Fault.AttemptCountedAtAnotherPeak, "is not shown its result of duel 00000000... waiting as ")]
        [InlineData(Fault.ReplayOfAnotherRecord, "is not shown the end of duel 00000000... as both bots played it, with the first bot's replay")]
        [InlineData(Fault.AttemptStillOpen, "bot 0 (Planner3, test player 0001...) still has an attempt open")]
        [InlineData(Fault.WaitingResultLost, "bot 0 (Planner3, test player 0001...) is shown 0 waiting results, which are not the 1 it has")]
        [InlineData(Fault.EndedDuelLost, " results, which are not those of the ")]
        [InlineData(Fault.EndNotNew, "is not shown duel 00000000... as both bots played it")]
        [InlineData(Fault.RatingChangeLost, "is shown a rating of 1500 after 1500, which its new results' changes do not give: 1500 to ")]
        [InlineData(Fault.RatingBoardWithAnotherRating, "bot 0 (Planner3, test player 0001...) is shown a rating of 2345, Unsettled")]
        [InlineData(Fault.RecordsOfAnotherDuel, "is shown other records")]
        [InlineData(Fault.CallFailed, "504 {\"title\":\"Gateway Timeout\"}")]
        public async Task A_wrong_answer_breaks_the_run_off_with_its_fault_named(Fault fault, string seen)
        {
            Seed(fault);

            _ = await Assert.ThrowsAsync<CheckBrokeOffException>(() => RunBotsAsync(4));

            Assert.Contains(seen, Assert.Single(_report.Failures), StringComparison.Ordinal);
        }

        [Fact]
        public async Task A_pool_that_runs_out_breaks_the_run_off_and_names_the_tool_that_fills_it()
        {
            Pool = new MemoryDuelPool();
            Pool.Fill(PoolBoards.Boards(3));

            _ = await Assert.ThrowsAsync<CheckBrokeOffException>(() => RunBotsAsync(4));

            Assert.Contains("(fill it with tools/duel-pool.sh)", Assert.Single(_report.Failures), StringComparison.Ordinal);
        }

        [Fact]
        public void The_book_finds_a_bot_given_its_own_result_or_one_outside_its_rating_s_window()
        {
            RunBot first = Bot(0);
            RunBot second = Bot(1);
            string wins = DuelRecordJson(WonAlongTheParPath(), Id(1));
            DuelStartAnswer opened = Answered(PlayingText(Id(1), "first", Noon + Day), DuelAnswerJson.ReadStart);
            DuelStartAnswer taken = Answered(PlayingText(Id(1), "second", Noon + Day), DuelAnswerJson.ReadStart);
            DuelBoard board = Assert.IsType<DuelStartAnswer.Playing>(opened).Attempt.Board;
            var sent = new SentAttempt(wins, BotBoard.Of(board.Level, CoveredLotCloud.Check.DuelRecords.Loaded(board)).ResultOf(wins));

            string FaultOf(RunBot asking, int rating)
            {
                var book = new DuelBook();
                Assert.Empty(book.Start(new[] { (first, opened) }).Faults);
                Assert.Empty(book.Send(new[] { (first, Id(1), sent, Answered(WaitedText(Id(1), WonPlay, Noon), DuelAnswerJson.ReadRecordAnswer)) }));
                _ = book.Show(new[] { (asking, Answered("{\"rating\":" + N(rating) + ",\"provisional\":true,\"waiting\":[],\"results\":[]}", DuelAnswerJson.ReadDuels)) });
                (StartCounts counts, IReadOnlyList<string> faults) = book.Start(new[] { (asking, taken) });
                Assert.Equal(new StartCounts(Waited: 1, Took: 1, TookNewer: 0, MetTwice: 0, Opened: 0, Full: 0, LeftFitting: 0), counts);
                return string.Join("; ", faults);
            }

            Assert.Equal("", FaultOf(second, 1700));
            Assert.Equal("", FaultOf(second, 1299));
            Assert.Equal(second + " takes a result of " + first + ", offered at 1500, outside the window of its rating 1702", FaultOf(second, 1702));
            Assert.Equal(first + " takes a result of " + first + ", its own", FaultOf(first, 1500));
        }

        [Fact]
        public async Task Friend_duels_make_a_long_record_whose_deletion_leaves_nothing_of_it()
        {
            const int Played = CheckOptions.MostFriendDuels;
            Pool.Fill(Enumerable.Repeat(BoardOne, Played));
            await new FriendDuelsRun(_ugs, _players, new MadeItems(FileOf("items")), _report).RunAsync(Played);

            Assert.Empty(_report.Failures);
            DuelRecord host = Cloud.RecordOf(UnityStandIn.PlayerOf(1));
            Assert.Equal((Played, DuelRules.MostWaiting, true), (host.Results.Count, host.Waiting.Count, host.Open.HasValue));
            Assert.Equal(Played, Cloud.RecordOf(UnityStandIn.PlayerOf(2)).Results.Count);
            await AssertDeletedAsync(Played + DuelRules.MostWaiting + 1);
        }

        [Fact]
        public async Task A_deletion_that_fails_is_asked_for_again_and_fails_its_expectation_all_the_same()
        {
            TestPlayer player = await _players.SignUpAsync();
            Cloud.ChangeRecord(player.Id, record => record);
            _unity.Fail(ModuleCall.DeleteMyDataFunction, 1);

            await new CloudSaveDeletion(_ugs, _report).RunAsync(player);

            Assert.False(Cloud.HasRecord(player.Id));
            Assert.Contains("DeleteMyData answered 504", Assert.Single(_report.Failures), StringComparison.Ordinal);
            Assert.Equal(2, _unity.CallsOf(ModuleCall.DeleteMyDataFunction));
        }

        [Fact]
        public async Task A_deletion_is_given_up_after_its_most_calls()
        {
            TestPlayer player = await _players.SignUpAsync();
            for (int call = 1; call <= CloudSaveDeletion.MostCalls; call++)
            {
                _unity.Fail(ModuleCall.DeleteMyDataFunction, call);
            }

            await new CloudSaveDeletion(_ugs, _report).RunAsync(player);

            _ = Assert.Single(_report.Failures);
            Assert.Equal(CloudSaveDeletion.MostCalls, _unity.CallsOf(ModuleCall.DeleteMyDataFunction));
        }

        /// <summary>
        /// Seeds the fault. Calls that come one after another give a run of four bots this order: in the first round each opens a
        /// duel and has one result waiting; in the second bot 0 takes bot 1's, bot 1 takes bot 2's, bot 2 takes bot 0's, and bot 3,
        /// whose own alone is left, opens another.
        /// </summary>
        private void Seed(Fault fault)
        {
            switch (fault)
            {
                case Fault.ResultGivenTwice:
                    _unity.Change(ModuleCall.StartDuelFunction, 6, _ => _unity.AnswersOf(ModuleCall.StartDuelFunction)[4].DeepClone());
                    break;
                case Fault.ResultOfABotMetBefore:
                    _unity.Before(ModuleCall.StartDuelFunction, 13, () => ForgetEveryOpponentOf(UnityStandIn.PlayerOf(1)));
                    break;
                case Fault.BoardGivenTwice:
                    _unity.Change(ModuleCall.StartDuelFunction, 2, WithTheBoardOfTheFirstDuel);
                    break;
                case Fault.FullWithNothingWaiting:
                    _unity.Change(ModuleCall.StartDuelFunction, 1, _ => new JObject { ["state"] = "full" });
                    break;
                case Fault.AttemptRefused:
                    _unity.Change(ModuleCall.SubmitDuelFunction, 1, _ => new JObject { ["verdict"] = "refused", ["refusal"] = DuelAnswerJson.NameOf(DuelRefusal.TooLate) });
                    break;
                case Fault.AttemptCountedAtAnotherPeak:
                    _unity.Change(ModuleCall.SubmitDuelFunction, 1, answer => With(answer, "waiting.mine.peak", answer.SelectToken("waiting.mine.peak")!.Value<int>() + 1));
                    break;
                case Fault.ReplayOfAnotherRecord:
                    _unity.Change(ModuleCall.SubmitDuelFunction, 5, answer => WithAMoveLess(answer, "replay"));
                    break;
                case Fault.AttemptStillOpen:
                    _unity.Change(ModuleCall.GetDuelsFunction, 1, WithAnAttemptOpen);
                    break;
                case Fault.WaitingResultLost:
                    _unity.Change(ModuleCall.GetDuelsFunction, 1, answer => With(answer, "waiting", new JArray()));
                    break;
                case Fault.EndedDuelLost:
                    _unity.Change(ModuleCall.GetDuelsFunction, 5, answer => With(answer, "results", new JArray(answer["results"]!.Skip(1))));
                    break;
                case Fault.EndNotNew:
                    _unity.Change(ModuleCall.GetDuelsFunction, 5, WithNoResultNew);
                    break;
                case Fault.RatingChangeLost:
                    _unity.Change(ModuleCall.GetDuelsFunction, 6, answer => With(answer, "rating", 1500));
                    break;
                case Fault.RatingBoardWithAnotherRating:
                    _unity.Change(ModuleCall.GetRatingBoardFunction, 1, answer => With(answer, "rating", 2345));
                    break;
                case Fault.RecordsOfAnotherDuel:
                    _unity.Change(ModuleCall.GetDuelFunction, 1, answer => WithAMoveLess(answer, "theirs"));
                    break;
                case Fault.CallFailed:
                    _unity.Fail(ModuleCall.StartDuelFunction, 3);
                    break;
                default:
                    throw new XunitException(fault + " is not seeded.");
            }
        }

        private Task RunBotsAsync(int count) => new DuelBotsRun(_ugs, _players, new MadeItems(FileOf("items")), _report).RunAsync(count);

        /// <summary>The program's deletion of every player the run made: no duel, code or record is left, of the duels the run made and noted.</summary>
        private async Task AssertDeletedAsync(int duels)
        {
            Assert.Equal(duels, Cloud.Duels.Count);
            Assert.Equal(duels, File.ReadAllLines(FileOf("items")).Count(item => !item.StartsWith("test-duel-code-", StringComparison.Ordinal)));
            var deletion = new CloudSaveDeletion(_ugs, _report);
            foreach (TestPlayer player in _players.Made)
            {
                await deletion.RunAsync(player);
            }

            Assert.Empty(_report.Failures);
            Assert.DoesNotContain(_players.Made, player => Cloud.HasRecord(player.Id));
            Assert.Empty(Cloud.Duels);
        }

        /// <summary>The module's answer to a player's call, each call a second after the one before it.</summary>
        private async Task<object?> AnswerAsync(string player, string function, JObject parameters)
        {
            DateTimeOffset now = Noon + TimeSpan.FromSeconds(++_seconds);
            string Given(string parameter) => parameters.Value<string>(parameter) ?? throw new XunitException(function + " is called with no " + parameter + ".");
            switch (function)
            {
                case ModuleCall.StartDuelFunction:
                    return await DuelsOf(player, now).StartAsync();
                case ModuleCall.CreateFriendDuelFunction:
                    return await DuelsOf(player, now).CreateFriendAsync();
                case ModuleCall.JoinFriendDuelFunction:
                    return await DuelsOf(player, now).JoinFriendAsync(Given(ModuleCall.CodeParameter));
                case ModuleCall.SubmitDuelFunction:
                    return await DuelsOf(player, now).SubmitAsync(Given(ModuleCall.RecordParameter));
                case ModuleCall.GetDuelsFunction:
                    return await DuelsOf(player, now).GetAsync();
                case ModuleCall.GetDuelFunction:
                    return await DuelsOf(player, now).ReplaysAsync(Given(ModuleCall.DuelParameter));
                case ModuleCall.GetRatingBoardFunction:
                    return await new RatingBoard(Cloud, player, new FixedTimeProvider(now)).GetAsync();
                case ModuleCall.DeleteMyDataFunction:
                    await DeleteDataAsync(player, now);
                    return null;
                default:
                    throw new XunitException("The runs call no " + function + ".");
            }
        }

        private void ForgetEveryOpponentOf(string player)
        {
            foreach (TestPlayer opponent in _players.Made)
            {
                Cloud.ChangeRecord(player, record => record.Forgetting(opponent.Id));
            }
        }

        private JToken WithTheBoardOfTheFirstDuel(JToken answer)
        {
            JToken first = _unity.AnswersOf(ModuleCall.StartDuelFunction)[0];
            return With(With(answer, "attempt.text", first.SelectToken("attempt.text")!), "attempt.par", first.SelectToken("attempt.par")!);
        }

        private JToken WithAnAttemptOpen(JToken answer)
        {
            answer["open"] = _unity.AnswersOf(ModuleCall.StartDuelFunction)[0]["attempt"]!.DeepClone();
            return answer;
        }

        private static JToken WithNoResultNew(JToken answer)
        {
            foreach (JObject result in answer["results"]!.OfType<JObject>())
            {
                _ = result.Remove("new");
            }

            return answer;
        }

        /// <summary>The answer with the record it holds as the member one move shorter: a record all the same, but not the one that was sent.</summary>
        private static JToken WithAMoveLess(JToken answer, string member)
        {
            JObject record = JObject.Parse(answer.Value<string>(member) ?? throw new XunitException("The answer has no " + member + "."));
            record["actions"]!.Last!.Remove();
            return With(answer, member, record.ToString(Formatting.None));
        }

        /// <summary>The answer with another value at the path.</summary>
        private static JToken With(JToken answer, string path, JToken value)
        {
            JToken replaced = answer.SelectToken(path) ?? throw new XunitException("The answer has no " + path + ".");
            replaced.Replace(value.DeepClone());
            return answer;
        }

        private static RunBot Bot(int number) =>
            new(number, new TestPlayer(UnityStandIn.PlayerOf(number + 1), "token", "session"));

        private static T Answered<T>(string answer, Func<string, FileLoadResult<T>> read)
            where T : class =>
            Assert.IsType<FileLoadResult<T>.Loaded>(read("{\"output\":" + answer + "}")).Value;

        private string FileOf(string name) => Path.Combine(_folder.FullName, name);
    }
}
