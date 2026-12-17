using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Bot;
using PuzzleCore.Bot.Jam;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Search;

namespace CoveredLotCloud.Check
{
    /// <summary>The engine's planner bots, the only ones that may play the Daily Lot: Greedy and Expert read the covered colours.</summary>
    public enum PlannerBot
    {
        /// <summary>One move ahead on what single tags say (ceiling D1), with a mistake on 15% of its moves.</summary>
        Planner1,

        /// <summary>Three moves ahead on what the tags about each cover say together (ceiling D2), with a mistake on 5% of its moves: the greybox reference.</summary>
        Planner3,
    }

    /// <summary>
    /// Today's board as the bots play it: served by GetDaily, loaded as the module loads it, and built as the engine's bots
    /// take a level, with its par path.
    /// </summary>
    public sealed class BotBoard
    {
        /// <summary>A day's pack has one level, in slot 0.</summary>
        private static readonly LevelIndex OnlySlot = new(0);

        private readonly BuiltLevel _built;

        private BotBoard(ServedBoard served, DailyBoard loaded, BuiltLevel built)
        {
            Served = served;
            Loaded = loaded;
            _built = built;
        }

        public ServedBoard Served { get; }

        public DailyBoard Loaded { get; }

        /// <summary>The served board, its par path solved. Throws <see cref="CheckBrokeOffException"/> as <see cref="DailyRecords.Of"/> does.</summary>
        public static BotBoard Of(ServedBoard served)
        {
            DailyBoard loaded = DailyRecords.Loaded(served);
            PeakParResult.Found found = DailyRecords.SolvedParPath(loaded);
            return new BotBoard(served, loaded, new BuiltLevel(loaded.Level, found.Peak, found.Path, Option.None<DeductionGrade.Graded>()));
        }

        /// <summary>
        /// The bot's moves in its run of the number, which seeds the run's own stream. The engine's BotRunner plays moves
        /// only, never a spare, a rewind, Insight or a concession, so the moves replay in DailyProof mode.
        /// </summary>
        public ReadOnlyArray<Exit> MovesOf(PlannerBot bot, int run)
        {
            BotProfile profile = ProfileOf(bot);
            LotLevel level = _built.Level;
            BotRun<LotState, Exit, ExitRejection> played = BotRunner.Run(
                new JamRules(level), LotState.Start(level), profile, LotBots.PolicyFor(profile, _built),
                BotStreams.For(Served.Level.Pack, OnlySlot, profile, run), LotBots.MoveCapFor(level));
            return ReadOnlyArray.CopyOf(played.Steps.Select(step => step.Move));
        }

        private static BotProfile ProfileOf(PlannerBot bot) => bot switch
        {
            PlannerBot.Planner1 => LotBots.Planner1,
            PlannerBot.Planner3 => LotBots.Planner3,
            _ => throw new ArgumentOutOfRangeException(nameof(bot), bot, "Not a planner bot."),
        };
    }

    /// <summary>
    /// The bots' run (docs/daily-lot-server.md section 3), Q182's multiplayer test on one board: fresh test players play
    /// today's test board with the engine's planner bots, Planner3 and Planner1 by turns, and each sends its counted attempt,
    /// which the module must count as its own code judges the record offline. The first bot plays alone, so its answer gives
    /// the day's figures before the others play; the others then open, play and send at once, and the first bot's next
    /// GetDaily must find the figures grown by exactly their attempts: less means an update was lost, more that another
    /// player changed them meanwhile. The run shows how long GetDaily and SubmitDaily took. It runs before the release only,
    /// since the release's figures never hold a bot (Q101).
    /// </summary>
    public sealed class BotsRun
    {
        private readonly UgsRest _ugs;
        private readonly TestPlayers _players;
        private readonly CheckReport _report;
        private readonly ConcurrentBag<TimedAnswer> _getDailyAnswers = new();
        private readonly ConcurrentBag<TimedAnswer> _submitDailyAnswers = new();

        public BotsRun(UgsRest ugs, TestPlayers players, CheckReport report)
        {
            _ugs = ugs;
            _players = players;
            _report = report;
        }

        /// <summary>The run with this many bots, each a new test player, made one after another before any plays.</summary>
        public async Task RunAsync(int count)
        {
            var bots = new List<TestPlayer>();
            for (int index = 0; index < count; index++)
            {
                bots.Add(await _players.SignUpAsync());
            }

            BotBoard board = await OpenFirstAsync(bots[0]);
            BotAttempt alone = await PlayAsync(bots[0], 0, board);
            if (!alone.Counted.TryGet(out DailyRecordAnswer.Counted? first))
            {
                throw new CheckBrokeOffException("The first bot was not counted, so the day's figures before the others played are not known.");
            }

            BotAttempt[] others = await Task.WhenAll(bots.Skip(1).Select((bot, offset) => OpenAndPlayAsync(bot, offset + 1, board)));
            await ExpectTheFiguresGrewAsync(bots[0], board, first.Figures, others);
            Console.WriteLine(AnswersOf(ModuleCall.GetDailyFunction, _getDailyAnswers));
            Console.WriteLine(AnswersOf(ModuleCall.SubmitDailyFunction, _submitDailyAnswers));
        }

        /// <summary>The first bot's GetDaily, which must open today's board: the board every bot then plays.</summary>
        private async Task<BotBoard> OpenFirstAsync(TestPlayer bot)
        {
            Reply reply = await TimedAsync(_getDailyAnswers, () => GetDailyAsync(bot));
            if (DailyReplies.IsNoBoard(reply))
            {
                throw new CheckBrokeOffException("The pool holds no board for today: fill it with tools/daily-pool.sh, then run again.");
            }

            string expectation = NameOf(0, bot) + " opens today's board";
            if (!DailyReplies.OpenIn(reply).TryGet(out ServedBoard? served))
            {
                _report.Expect(false, expectation, reply);
                throw new CheckBrokeOffException("GetDaily did not open today's board for the first bot.");
            }

            _report.Expect(true, expectation, reply);
            return BotBoard.Of(served);
        }

        /// <summary>A bot after the first: its GetDaily must open the board the first was served, which it then plays.</summary>
        private async Task<BotAttempt> OpenAndPlayAsync(TestPlayer bot, int index, BotBoard board)
        {
            string expectation = NameOf(index, bot) + " opens the board the first bot was served";
            Reply reply;
            try
            {
                reply = await TimedAsync(_getDailyAnswers, () => GetDailyAsync(bot));
            }
            catch (HttpRequestException failed)
            {
                _report.Expect(false, expectation, "network: " + failed.Message);
                return BotAttempt.NotOpened;
            }
            catch (TaskCanceledException failed)
            {
                _report.Expect(false, expectation, "timed out: " + failed.Message);
                return BotAttempt.NotOpened;
            }

            bool opened = DailyReplies.OpenIn(reply).TryGet(out ServedBoard? served) && DailyReplies.SameBoard(served, board.Served);
            _report.Expect(opened, expectation, reply);
            return opened ? await PlayAsync(bot, index, board) : BotAttempt.NotOpened;
        }

        /// <summary>
        /// The bot plays the board it has opened and sends the record, which the module must count as its own code judges
        /// the record offline.
        /// </summary>
        private async Task<BotAttempt> PlayAsync(TestPlayer bot, int index, BotBoard board)
        {
            string record = DailyRecords.Played(board.Served, board.MovesOf(PlannerOf(index), index));
            DailyResult judged = DailyJudgement.Of(record, board.Served.Level, board.Loaded) is DailyJudgement.Finished finished
                ? finished.Result
                : throw new InvalidOperationException("The module's own judgement does not count a bot's finished run.");
            string expectation = NameOf(index, bot) + " is counted as " + DailyResults.Describe(judged) + ", as the module judges its record offline";
            Reply reply;
            try
            {
                reply = await TimedAsync(_submitDailyAnswers, () => _ugs.CallAsync(bot, ModuleCall.SubmitDailyFunction,
                    new JObject { [ModuleCall.RecordParameter] = record }));
            }
            catch (HttpRequestException failed)
            {
                _report.Expect(false, expectation, "network: " + failed.Message);
                return BotAttempt.OpenedOnly;
            }
            catch (TaskCanceledException failed)
            {
                _report.Expect(false, expectation, "timed out: " + failed.Message);
                return BotAttempt.OpenedOnly;
            }

            Option<DailyRecordAnswer.Counted> counted = DailyReplies.CountedIn(reply);
            _report.Expect(counted.TryGet(out DailyRecordAnswer.Counted? answer) && DailyResults.Same(answer.Result, judged), expectation, reply);
            return new BotAttempt(true, counted);
        }

        /// <summary>
        /// The first bot's next GetDaily serves its counted attempt, with the day's figures grown since its own answer by
        /// exactly the other bots' attempts, as their answers give them.
        /// </summary>
        private async Task ExpectTheFiguresGrewAsync(TestPlayer firstBot, BotBoard board, DailyTally before, IReadOnlyCollection<BotAttempt> others)
        {
            Reply reply = await TimedAsync(_getDailyAnswers, () => GetDailyAsync(firstBot));
            if (!DailyReplies.CountedDayIn(reply).TryGet(out DailyAnswer.Counted? counted) || !DailyReplies.SameBoard(counted.Board, board.Served))
            {
                _report.Expect(false, "the first bot's next GetDaily serves its counted attempt and the day's figures", reply);
                return;
            }

            FiguresChange expected = FiguresChange.Of(others);
            FiguresChange grown = FiguresChange.Between(before, counted.Figures);
            _report.Expect(grown == expected, "the day's figures grew by exactly the other bots' attempts: " + expected, "they grew by " + grown);
        }

        private Task<Reply> GetDailyAsync(TestPlayer bot) => _ugs.CallAsync(bot, ModuleCall.GetDailyFunction, new JObject());

        /// <summary>The bot of the number: Planner3, the reference, first, then Planner1 and Planner3 by turns.</summary>
        private static PlannerBot PlannerOf(int index) => index % 2 == 0 ? PlannerBot.Planner3 : PlannerBot.Planner1;

        private static string NameOf(int index, TestPlayer bot) =>
            "bot " + index.ToString(CultureInfo.InvariantCulture) + " (" + PlannerOf(index) switch
            {
                PlannerBot.Planner1 => "Planner1",
                PlannerBot.Planner3 => "Planner3",
                var other => throw new ArgumentOutOfRangeException(nameof(index), other, "Not a planner bot."),
            } + ", " + bot + ")";

        /// <summary>The call's answer, its status and time noted once it answered.</summary>
        private static async Task<Reply> TimedAsync(ConcurrentBag<TimedAnswer> answers, Func<Task<Reply>> call)
        {
            long started = Stopwatch.GetTimestamp();
            Reply reply = await call();
            answers.Add(new TimedAnswer(reply.Status, Stopwatch.GetElapsedTime(started).TotalMilliseconds));
            return reply;
        }

        /// <summary>
        /// How many of the function's calls answered with each status, the median time they took and the longest. A call
        /// whose writes other calls kept changing until it ran out of tries answers with an error status.
        /// </summary>
        private static string AnswersOf(string function, IReadOnlyCollection<TimedAnswer> answers)
        {
            if (answers.Count == 0)
            {
                return function + ": no call answered";
            }

            double[] sorted = answers.Select(answer => answer.Milliseconds).Order().ToArray();
            int middle = sorted.Length / 2;
            double median = sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
            string statuses = string.Join(", ", answers.GroupBy(answer => (int)answer.Status).OrderBy(group => group.Key)
                .Select(group => group.Count().ToString(CultureInfo.InvariantCulture) + " answered " + group.Key.ToString(CultureInfo.InvariantCulture)));
            return function + ": " + statuses + "; median " + Shown(median) + ", longest " + Shown(sorted[^1]);
        }

        private static string Shown(double milliseconds) => Math.Round(milliseconds).ToString("0", CultureInfo.InvariantCulture) + " ms";

        /// <summary>A call's answer: its status, and how long it took from the call to the answer.</summary>
        private sealed record TimedAnswer(HttpStatusCode Status, double Milliseconds);

        /// <summary>How far a bot got: whether GetDaily opened the board for it, and the answer that counted its record, if one did.</summary>
        private sealed record BotAttempt(bool Opened, Option<DailyRecordAnswer.Counted> Counted)
        {
            public static BotAttempt NotOpened { get; } = new(false, Option.None<DailyRecordAnswer.Counted>());

            public static BotAttempt OpenedOnly { get; } = new(true, Option.None<DailyRecordAnswer.Counted>());
        }

        /// <summary>
        /// A change of the day's figures: how many more attempts were opened, won, failed and conceded, and the change of the
        /// wins at each peak, written in the peaks' order with the peaks that did not change left out.
        /// </summary>
        private sealed record FiguresChange(int Opened, int Won, int Failed, int Conceded, string WinsByPeak)
        {
            /// <summary>The change the attempts make, as their answers give them.</summary>
            public static FiguresChange Of(IReadOnlyCollection<BotAttempt> attempts)
            {
                List<DailyResult> results = attempts
                    .SelectMany(attempt => attempt.Counted.TryGet(out DailyRecordAnswer.Counted? counted) ? new[] { counted.Result } : Array.Empty<DailyResult>())
                    .ToList();
                return new FiguresChange(
                    attempts.Count(attempt => attempt.Opened),
                    results.Count(result => result.End == DailyEnd.Won),
                    results.Count(result => result.End == DailyEnd.Failed),
                    results.Count(result => result.End == DailyEnd.Conceded),
                    WinsText(results.Where(result => result.End == DailyEnd.Won).GroupBy(result => result.Peak.Bays.Value)
                        .Select(group => (group.Key, group.Count()))));
            }

            /// <summary>The change from the figures before to those after.</summary>
            public static FiguresChange Between(DailyTally before, DailyTally after) =>
                new(after.Opened - before.Opened, after.Won - before.Won, after.Failed - before.Failed, after.Conceded - before.Conceded,
                    WinsText(after.WinsByPeak.Keys.Union(before.WinsByPeak.Keys).Select(peak => (peak.Value, WinsAt(after, peak) - WinsAt(before, peak)))));

            public override string ToString() =>
                "opened " + Signed(Opened) + ", won " + Signed(Won) + ", failed " + Signed(Failed) + ", conceded " + Signed(Conceded)
                + (WinsByPeak.Length == 0 ? "" : ", wins at " + WinsByPeak);

            private static int WinsAt(DailyTally figures, CapacityCount peak) => figures.WinsByPeak.TryGetValue(peak, out int wins) ? wins : 0;

            private static string WinsText(IEnumerable<(int Peak, int Wins)> wins) =>
                string.Join(", ", wins.Where(change => change.Wins != 0).OrderBy(change => change.Peak)
                    .Select(change => "peak " + change.Peak.ToString(CultureInfo.InvariantCulture) + " " + Signed(change.Wins)));

            private static string Signed(int count) => (count >= 0 ? "+" : "") + count.ToString(CultureInfo.InvariantCulture);
        }
    }
}
