using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The duel bots' run (docs/duel-server.md section 12): fresh test players play rated duels against each other with the
    /// engine's planner bots, Planner3 and Planner1 by turns. In each of the first rounds all of them call StartDuel at once,
    /// then send their attempts at once, then ask GetDuels at once, the hardest rush so many players can make: the first
    /// round takes a board from the pool for each, and the next ones have every bot reach for the same oldest results. In the
    /// last round they come one after another, as players do on a quiet day, each asking GetDuels first, as the phone does when
    /// the player opens the duels. Every answer is checked against all the answers before it (<see cref="DuelBook"/>), so a
    /// result two bots took, a board served twice, and a result or a rating change lost or made twice each shows. At the end
    /// each bot asks for the rating board, and for the replays of a duel it finished. The run shows what each round's
    /// StartDuel calls came to and how long every function took. It breaks off at the first answer that does not fit, since
    /// the next ones could not be checked against it.
    /// </summary>
    public sealed class DuelBotsRun
    {
        /// <summary>
        /// The rounds in which all bots play at once: a bot that takes no result in the first three has three waiting, so the
        /// fourth shows what such a player gets.
        /// </summary>
        public const int RoundsAtOnce = 4;

        /// <summary>The most bots that play the last round, one after another.</summary>
        public const int MostInTurn = 20;

        /// <summary>The most faults a failure's line names.</summary>
        private const int MostNamed = 5;

        private readonly TestPlayers _players;
        private readonly CheckReport _report;
        private readonly DuelCalls _calls;
        private readonly DuelBook _book = new();

        public DuelBotsRun(UgsRest ugs, TestPlayers players, MadeItems items, CheckReport report)
        {
            _players = players;
            _report = report;
            _calls = new DuelCalls(ugs, items);
        }

        /// <summary>The run with this many bots, each a new test player, made one after another before any plays.</summary>
        public async Task RunAsync(int count)
        {
            var bots = new List<RunBot>();
            for (int number = 0; number < count; number++)
            {
                bots.Add(new RunBot(number, await _players.SignUpAsync()));
            }

            for (int round = 1; round <= RoundsAtOnce; round++)
            {
                await PlayAtOnceAsync("round " + round.ToString(CultureInfo.InvariantCulture) + " at once", bots);
            }

            await PlayInTurnAsync("the round in turn", bots);
            await ExpectNoRowAsync(bots);
            await ExpectTheReplaysAsync(bots);
            foreach (string line in _book.Outcomes())
            {
                Console.WriteLine(line);
            }
        }

        private async Task PlayAtOnceAsync(string round, IReadOnlyList<RunBot> bots)
        {
            var calls = new RoundCalls();
            StartCounts counts = await PlayAsync(round, bots, calls);
            await ShowAsync(round, bots, calls);
            WriteRound(round, counts, calls);
        }

        private async Task PlayInTurnAsync(string round, IReadOnlyList<RunBot> bots)
        {
            var calls = new RoundCalls();
            var turns = new List<StartCounts>();
            foreach (RunBot bot in bots.Take(MostInTurn))
            {
                var inTurn = new[] { bot };
                await ShowAsync(round, inTurn, calls);
                turns.Add(await PlayAsync(round, inTurn, calls));
            }

            await ShowAsync(round, bots, calls);
            WriteRound(round, turns.Aggregate((before, next) => before.Then(next)), calls);
        }

        private static void WriteRound(string round, StartCounts counts, RoundCalls calls)
        {
            Console.WriteLine(round + ": " + counts);
            foreach (TimedCalls timed in new[] { calls.Start, calls.Submit, calls.Get })
            {
                Console.WriteLine(round + ": " + timed);
            }
        }

        /// <summary>
        /// The bots' StartDuel, then the attempt of each bot that was given one, played and sent: what the starts came to.
        /// </summary>
        private async Task<StartCounts> PlayAsync(string round, IReadOnlyList<RunBot> bots, RoundCalls calls)
        {
            IReadOnlyList<DuelStartAnswer> answers = await AskAsync(round, bots, calls.Start, bot => _calls.StartAsync(bot.Player), DuelCalls.StartIn);
            (StartCounts counts, IReadOnlyList<string> faults) = _book.Start(bots.Zip(answers).ToList());
            Require(round + ": StartDuel gives " + Named(bots) + " a waiting result that fits, a new duel with a board of its own, or neither with three results waiting", faults);

            BotAttempt[] played = await Task.WhenAll(bots.Zip(answers)
                .SelectMany(one => one.Second is DuelStartAnswer.Playing given ? new[] { (Bot: one.First, given.Attempt.Board) } : Array.Empty<(RunBot Bot, DuelBoard Board)>())
                .Select(one => Task.Run(() => BotAttempt.Played(one.Bot, one.Board))));
            if (played.Length > 0)
            {
                await SendAsync(round, played, calls);
            }

            return counts;
        }

        /// <summary>The attempts sent at once, each of which the module must count as its own code judges the record offline.</summary>
        private async Task SendAsync(string round, IReadOnlyList<BotAttempt> played, RoundCalls calls)
        {
            IReadOnlyList<DuelRecordAnswer> answers = await AskAsync(
                round, played, calls.Submit, one => _calls.SubmitAsync(one.Bot.Player, one.Sent.Record), DuelCalls.RecordAnswerIn);
            IReadOnlyList<string> faults = _book.Send(played.Zip(answers, (one, answer) => (one.Bot, one.Duel, one.Sent, answer)).ToList());
            Require(round + ": SubmitDuel counts the attempts of " + Named(played) + " as the module judges them offline: a first one waits, a second one ends its duel", faults);
        }

        private async Task ShowAsync(string round, IReadOnlyList<RunBot> bots, RoundCalls calls)
        {
            IReadOnlyList<DuelsAnswer> answers = await AskAsync(round, bots, calls.Get, bot => _calls.GetDuelsAsync(bot.Player), DuelCalls.DuelsIn);
            Require(round + ": GetDuels shows " + Named(bots) + " all its duels and no other, as both bots played them, and its rating moved by each new result",
                _book.Show(bots.Zip(answers).ToList()));
        }

        /// <summary>The bots' GetRatingBoard at once: each its rating, and no row of its own, since so few duels settle no rating.</summary>
        private async Task ExpectNoRowAsync(IReadOnlyList<RunBot> bots)
        {
            const string What = "the rating board";
            var calls = new TimedCalls(ModuleCall.GetRatingBoardFunction);
            IReadOnlyList<RatingBoardAnswer> answers = await AskAsync(What, bots, calls, bot => _calls.GetRatingBoardAsync(bot.Player), DuelCalls.RatingBoardIn);
            Require(What + ": GetRatingBoard shows " + Named(bots) + " its rating, not settled yet, and no row of its own", bots.Zip(answers)
                .Where(one => one.Second.Standing is not RatingBoardStanding.Unsettled || one.Second.Rating != _book.RatingOf(one.First))
                .Select(one => one.First + " is shown a rating of " + one.Second.Rating.ToString(CultureInfo.InvariantCulture) + ", " + one.Second.Standing.GetType().Name)
                .ToList());
            Console.WriteLine(calls);
        }

        /// <summary>GetDuel at once of the bots that finished a duel, each for its last one: the board, and both records, as the two bots sent them.</summary>
        private async Task ExpectTheReplaysAsync(IReadOnlyList<RunBot> bots)
        {
            const string What = "the replays";
            var calls = new TimedCalls(ModuleCall.GetDuelFunction);
            var asked = bots.SelectMany(bot => _book.EndedOf(bot).TakeLast(1).Select(duel => (Bot: bot, Duel: duel))).ToList();
            IReadOnlyList<DuelReplaysAnswer> answers = await AskAsync(
                What, asked, calls, one => _calls.GetDuelAsync(one.Bot.Player, one.Duel.Board.Duel), DuelCalls.ReplaysIn);
            Require(What + ": GetDuel shows " + Named(asked) + " the records both bots of its last duel sent", asked.Zip(answers)
                .Where(one => !AreOf(one.Second, one.First.Duel, one.First.Bot))
                .Select(one => one.First.Bot + " is shown other records")
                .ToList());
            Console.WriteLine(calls);
        }

        private static bool AreOf(DuelReplaysAnswer answer, BookedDuel.Ended duel, RunBot bot)
        {
            (SentAttempt mine, SentAttempt theirs) = duel.First == bot ? (duel.FirstSent, duel.SecondSent) : (duel.SecondSent, duel.FirstSent);
            return answer is DuelReplaysAnswer.Replays replays
                && DuelCalls.IsOf(replays, duel.Board)
                && replays.Mine.TryGet(out string? shown) && shown == mine.Record
                && replays.Theirs.TryGet(out string? other) && other == theirs.Record;
        }

        /// <summary>
        /// The call made for each at once and timed, and the answers read, in their order. Breaks the run off when a call failed
        /// or its answer does not read, once every call has answered.
        /// </summary>
        private async Task<IReadOnlyList<TAnswer>> AskAsync<TAsk, TAnswer>(
            string what, IReadOnlyList<TAsk> asks, TimedCalls timed, Func<TAsk, Task<Reply>> call, Func<Reply, Option<TAnswer>> read)
            where TAnswer : class
        {
            Asked<TAnswer>[] asked = await Task.WhenAll(asks.Select(ask => AskOneAsync(() => timed.TimeAsync(() => call(ask)), read)));
            List<string> failed = asked.OfType<Asked<TAnswer>.Failed>().Select(one => one.Seen).ToList();
            if (failed.Count > 0)
            {
                Console.WriteLine(what + ": " + timed);
                Require(what + ": every call is answered", failed);
            }

            return asked.OfType<Asked<TAnswer>.Answered>().Select(one => one.Answer).ToList();
        }

        private static async Task<Asked<TAnswer>> AskOneAsync<TAnswer>(Func<Task<Reply>> call, Func<Reply, Option<TAnswer>> read)
            where TAnswer : class
        {
            try
            {
                Reply reply = await call();
                return read(reply).TryGet(out TAnswer? answer) ? new Asked<TAnswer>.Answered(answer) : new Asked<TAnswer>.Failed(reply.Describe());
            }
            catch (HttpRequestException failed)
            {
                return new Asked<TAnswer>.Failed("network: " + failed.Message);
            }
            catch (TaskCanceledException failed)
            {
                return new Asked<TAnswer>.Failed("timed out: " + failed.Message);
            }
        }

        /// <summary>Notes the expectation, which holds when there is no fault, and breaks the run off when there is one.</summary>
        private void Require(string expectation, IReadOnlyList<string> faults)
        {
            string more = faults.Count > MostNamed ? "; and " + (faults.Count - MostNamed).ToString(CultureInfo.InvariantCulture) + " more" : "";
            _report.Expect(faults.Count == 0, expectation, string.Join("; ", faults.Take(MostNamed)) + more);
            if (faults.Count > 0)
            {
                throw new CheckBrokeOffException("The next answers could not be checked against the run's duels so far.");
            }
        }

        private static string Named<T>(IReadOnlyList<T> asked) =>
            asked.Count == 1 ? asked[0]!.ToString()! : "each of " + asked.Count.ToString(CultureInfo.InvariantCulture) + " bots";

        /// <summary>A round's calls of each function.</summary>
        private sealed class RoundCalls
        {
            public TimedCalls Start { get; } = new(ModuleCall.StartDuelFunction);

            public TimedCalls Submit { get; } = new(ModuleCall.SubmitDuelFunction);

            public TimedCalls Get { get; } = new(ModuleCall.GetDuelsFunction);
        }

        /// <summary>A bot's attempt at a duel, played: its record names the duel's level, and its result is the module's own judgement of it.</summary>
        private sealed record BotAttempt(RunBot Bot, DuelId Duel, SentAttempt Sent)
        {
            public static BotAttempt Played(RunBot bot, DuelBoard served)
            {
                var board = BotBoard.Of(served.Level, DuelRecords.Loaded(served));
                string record = DuelRecords.Played(served, board.MovesOf(bot.Planner, bot.Number));
                return new BotAttempt(bot, served.Duel, new SentAttempt(record, board.ResultOf(record)));
            }

            public override string ToString() => Bot.ToString();
        }

        /// <summary>What a call came to. Closed set: its answer, or what was seen instead.</summary>
        private abstract record Asked<TAnswer>
        {
            private Asked()
            {
            }

            public sealed record Answered(TAnswer Answer) : Asked<TAnswer>;

            public sealed record Failed(string Seen) : Asked<TAnswer>;
        }
    }
}
