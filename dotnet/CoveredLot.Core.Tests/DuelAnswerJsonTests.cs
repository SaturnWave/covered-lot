using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' answers as the phone reads them from Cloud Code's replies (docs/duel-server.md). Every refusal, seat and
    /// outcome has its own name, which reads back. A time reads only as a real day and a time of day to the second in UTC,
    /// written <c>yyyy-MM-ddTHH:mm:ssZ</c>. Each answer the module writes reads back to the same answer: StartDuel's attempt,
    /// full and no board; SubmitDuel's waiting result, a duel ended with the first player's replay and one ended without it,
    /// and every refusal; GetDuels' rating, open attempt, waiting results and results, played and void; GetDuel's replays and
    /// unknown; and BlockOpponent's blocked and unknown. A reply out of the contract is invalid at the path of its fault.
    /// </summary>
    public sealed class DuelAnswerJsonTests
    {
        private const string Due = "2026-12-21T12:00:00Z";
        private const string Hex = "0123456789abcdef0123456789abcdef";
        private const string Won = "{\"end\":\"won\",\"peak\":4,\"par\":4}";
        private const string Failed = "{\"end\":\"failed\",\"peak\":3,\"par\":4}";
        private const string Unsent = "{\"end\":\"unsent\"}";
        private const string Waiting = "{\"duel\":\"" + Hex + "\",\"mine\":" + Won + ",\"since\":\"" + Due + "\"}";
        private const string Played =
            "{\"duel\":\"" + Hex + "\",\"outcome\":\"won\",\"mine\":" + Won + ",\"theirs\":" + Failed
            + ",\"opponent\":[12,345],\"rating\":{\"before\":1500,\"after\":1662},\"at\":\"" + Due + "\"}";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private static readonly DuelId Duel = Parsed(Hex);

        private static readonly DuelPlay WonPlay = Counted(DailyEnd.Won, 4, 4);

        private static readonly DuelPlay FailedPlay = Counted(DailyEnd.Failed, 3, 4);

        /// <summary>A record the engine reads: form A's Level 1, lost along a losing order.</summary>
        private static readonly Lazy<string> Record = new(() =>
        {
            CatalogueEntry entry = ShippedCatalogue.Listed()[0].Entry;
            var session = new GameSession(entry);
            LosingOrders.Play(session, LosingOrders.For(entry));
            return session.Record.TryGet(out ActionRecord<Exit>? record)
                ? RecordJson.Write(record, ExitJson.Instance)
                : throw new XunitException(CatalogueDescriptions.Entry(entry) + " makes no record.");
        });

        /// <summary>The duels' calls, whose replies the phone reads.</summary>
        public enum DuelCall
        {
            StartDuel,
            SubmitDuel,
            GetDuels,
            GetDuel,
            BlockOpponent,
        }

        [Fact]
        public void Every_refusal_seat_and_outcome_has_its_own_name_which_reads_back()
        {
            DuelRefusal[] refusals = Enum.GetValues<DuelRefusal>();
            DuelSeat[] seats = Enum.GetValues<DuelSeat>();
            DuelOutcome[] outcomes = Enum.GetValues<DuelOutcome>();

            Assert.Equal(refusals, refusals.Select(reason => Some(DuelAnswerJson.RefusalNamed(DuelAnswerJson.NameOf(reason)))));
            Assert.Equal(seats, seats.Select(seat => Some(DuelAnswerJson.SeatNamed(DuelAnswerJson.NameOf(seat)))));
            Assert.Equal(outcomes, outcomes.Select(outcome => Some(DuelAnswerJson.OutcomeNamed(DuelAnswerJson.NameOf(outcome)))));
            Assert.Equal(refusals.Length, refusals.Select(DuelAnswerJson.NameOf).Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(new[] { "first", "second" }, seats.Select(DuelAnswerJson.NameOf));
            Assert.Equal(new[] { "won", "drawn", "lost" }, outcomes.Select(DuelAnswerJson.NameOf));
            Assert.False(DuelAnswerJson.RefusalNamed("late").HasValue);
            Assert.False(DuelAnswerJson.SeatNamed("First").HasValue);
            Assert.False(DuelAnswerJson.OutcomeNamed(DuelAnswerJson.VoidOutcome).HasValue);
        }

        [Theory]
        [InlineData("2026-12-21T12:00:00Z", true)]
        [InlineData("2024-02-29T23:59:59Z", true)]
        [InlineData("2025-02-29T12:00:00Z", false)]
        [InlineData("2026-13-01T12:00:00Z", false)]
        [InlineData("2026-12-21T24:00:00Z", false)]
        [InlineData("2026-12-21T12:60:00Z", false)]
        [InlineData("2026-12-21T12:00:60Z", false)]
        [InlineData("2026-12-21 12:00:00Z", false)]
        [InlineData("2026-12-21T12:00:00", false)]
        [InlineData("2026-12-21T12:00:00.000Z", false)]
        [InlineData("2026-12-21T12:00:00+00:00", false)]
        public void A_time_is_a_real_day_and_a_time_of_day_to_the_second_in_UTC(string text, bool isTime) =>
            Assert.Equal(isTime, DuelAnswerJson.IsTime(text));

        [Fact]
        public void StartDuel_s_answers_read_back_as_the_module_wrote_them()
        {
            PoolBoard board = PoolBoards.Board(1);

            DuelAttempt attempt = Assert.IsType<DuelStartAnswer.Playing>(
                Loaded(DuelAnswerJson.ReadStart, StartDuelAnswer.Playing(Duel, DuelSeat.Second, board, Noon + TimeSpan.FromDays(1)))).Attempt;

            Assert.Equal(Hex, attempt.Board.Duel.Hex);
            Assert.Equal(board.Text, attempt.Board.Text);
            Assert.Equal(board.Par.Bays.Value, attempt.Board.Par.Bays.Value);
            Assert.Equal(
                (DuelLevel.PackOf(Duel), DuelLevel.LevelOf(Duel), board.Fingerprint.Hex),
                (attempt.Board.Level.Pack, attempt.Board.Level.Level, attempt.Board.Level.Fingerprint.Hex));
            Assert.Equal((DuelSeat.Second, Due), (attempt.Seat, attempt.Due));
            Assert.IsType<DuelStartAnswer.Full>(Loaded(DuelAnswerJson.ReadStart, StartDuelAnswer.Full()));
            Assert.IsType<DuelStartAnswer.NoBoard>(Loaded(DuelAnswerJson.ReadStart, StartDuelAnswer.NoBoard()));
        }

        [Fact]
        public void SubmitDuel_s_answers_read_back_as_the_module_wrote_them()
        {
            var side = new DuelSide("player-of-the-test", new LeagueName(12, 345), DuelRatings.Start);
            DuelState waitingState = Some(DuelState.Opened(DuelKind.Rated, side, Noon).SentBy(DuelSeat.First, ResultOf(WonPlay), Noon + TimeSpan.FromHours(1)));
            KeptDuel kept = Kept(isSeen: false);
            KeptDuel conceded = Kept(isSeen: true) with { Theirs = Option.Some<DuelPlay>(new DuelPlay.Unsent()) };

            DuelWaiting waiting = Assert.IsType<DuelRecordAnswer.Waiting>(
                Loaded(DuelAnswerJson.ReadRecordAnswer, SubmitDuelAnswer.Waited(DuelWaitingAnswer.Of(Duel, waitingState)))).Result;
            DuelRecordAnswer.Ended ended = Assert.IsType<DuelRecordAnswer.Ended>(
                Loaded(DuelAnswerJson.ReadRecordAnswer, SubmitDuelAnswer.Ended(DuelResultAnswer.Of(kept), Option.Some(Record.Value))));
            DuelRecordAnswer.Ended unanswered = Assert.IsType<DuelRecordAnswer.Ended>(
                Loaded(DuelAnswerJson.ReadRecordAnswer, SubmitDuelAnswer.Ended(DuelResultAnswer.Of(conceded), Option.None<string>())));

            Assert.Equal((Hex, "2026-12-20T13:00:00Z", (DailyEnd.Won, 4, 4)), (waiting.Duel.Hex, waiting.Since, Shape(waiting.Mine)));
            Assert.Equal(PlayedShape(kept, DuelOutcome.Won), PlayedShape(ended.Result));
            Assert.Equal(Record.Value, Some(ended.TheirReplay));
            Assert.Equal((DuelOutcome.Won, false), (unanswered.Result.Outcome, unanswered.Result.IsNew));
            Assert.IsType<DuelPlay.Unsent>(unanswered.Result.Theirs);
            Assert.False(unanswered.TheirReplay.HasValue);
            foreach (DuelRefusal reason in Enum.GetValues<DuelRefusal>())
            {
                Assert.Equal(reason, Assert.IsType<DuelRecordAnswer.Refused>(Loaded(DuelAnswerJson.ReadRecordAnswer, SubmitDuelAnswer.Refused(reason))).Reason);
            }
        }

        [Fact]
        public void GetDuels_answer_reads_back_as_the_module_wrote_it()
        {
            PoolBoard board = PoolBoards.Board(2);
            var side = new DuelSide("player-of-the-test", new LeagueName(12, 345), DuelRatings.Start);
            DuelState waitingState = Some(DuelState.Opened(DuelKind.Rated, side, Noon).SentBy(DuelSeat.First, ResultOf(FailedPlay), Noon));
            KeptDuel kept = Kept(isSeen: false);
            KeptDuel voided = new(Parsed(new string('f', DuelId.Length)), Noon, WonPlay, Option.None<DuelPlay>(), Option.None<DuelOpponent>(), Option.None<DuelRatingChange>(), Seen: true);
            var answer = new GetDuelsAnswer(
                1662,
                isProvisional: false,
                DuelAttemptAnswer.Of(Duel, DuelSeat.First, board, Noon),
                new[] { DuelWaitingAnswer.Of(Duel, waitingState) },
                new[] { DuelResultAnswer.Of(kept), DuelResultAnswer.Of(voided) });

            DuelsAnswer read = Loaded(DuelAnswerJson.ReadDuels, answer);
            DuelsAnswer fresh = Loaded(DuelAnswerJson.ReadDuels, new GetDuelsAnswer(1500, isProvisional: true, null, Array.Empty<DuelWaitingAnswer>(), Array.Empty<DuelResultAnswer>()));

            Assert.Equal((1662, false), (read.Rating, read.IsProvisional));
            DuelAttempt open = Some(read.Open);
            Assert.Equal((Hex, DuelSeat.First, "2026-12-20T12:00:00Z", board.Text), (open.Board.Duel.Hex, open.Seat, open.Due, open.Board.Text));
            DuelWaiting waiting = Assert.Single(read.Waiting);
            Assert.Equal((Hex, "2026-12-20T12:00:00Z", (DailyEnd.Failed, 3, 4)), (waiting.Duel.Hex, waiting.Since, Shape(waiting.Mine)));
            Assert.Equal(2, read.Results.Count);
            Assert.Equal(PlayedShape(kept, DuelOutcome.Won), PlayedShape(Assert.IsType<DuelResult.Played>(read.Results[0])));
            DuelResult.Voided voidRead = Assert.IsType<DuelResult.Voided>(read.Results[1]);
            Assert.Equal((new string('f', DuelId.Length), "2026-12-20T12:00:00Z", false, (DailyEnd.Won, 4, 4)), (voidRead.Duel.Hex, voidRead.At, voidRead.IsNew, Shape(voidRead.Mine)));
            Assert.Equal((1500, true, false, 0, 0), (fresh.Rating, fresh.IsProvisional, fresh.Open.HasValue, fresh.Waiting.Count, fresh.Results.Count));
        }

        [Fact]
        public void GetDuel_s_and_BlockOpponent_s_answers_read_back_as_the_module_wrote_them()
        {
            DuelReplaysAnswer.Replays both = Assert.IsType<DuelReplaysAnswer.Replays>(
                Loaded(DuelAnswerJson.ReadReplays, GetDuelAnswer.Replays(Option.Some(Record.Value), Option.Some(Record.Value))));
            DuelReplaysAnswer.Replays mine = Assert.IsType<DuelReplaysAnswer.Replays>(
                Loaded(DuelAnswerJson.ReadReplays, GetDuelAnswer.Replays(Option.Some(Record.Value), Option.None<string>())));

            Assert.Equal((Record.Value, Record.Value), (Some(both.Mine), Some(both.Theirs)));
            Assert.Equal(Record.Value, Some(mine.Mine));
            Assert.False(mine.Theirs.HasValue);
            Assert.IsType<DuelReplaysAnswer.Unknown>(Loaded(DuelAnswerJson.ReadReplays, GetDuelAnswer.Unknown()));
            Assert.IsType<DuelBlockAnswer.Blocked>(Loaded(DuelAnswerJson.ReadBlock, BlockOpponentAnswer.Blocked()));
            Assert.IsType<DuelBlockAnswer.Unknown>(Loaded(DuelAnswerJson.ReadBlock, BlockOpponentAnswer.Unknown()));
        }

        [Theory]
        [MemberData(nameof(AnswersOutOfTheContract))]
        public void A_reply_out_of_the_contract_is_invalid_at_the_path_of_its_fault(DuelCall call, string answer, string path) =>
            Assert.Equal(new[] { path }, ProblemsOf(call, "{\"output\":" + answer + "}"));

        /// <summary>Each answer breaks the contract once, at the path given; a board's text and a record are made at run time.</summary>
        public static TheoryData<DuelCall, string, string> AnswersOutOfTheContract()
        {
            string attempt = "{\"duel\":\"" + Hex + "\",\"seat\":\"first\",\"text\":" + JsonConvert.ToString(PoolBoards.Board(1).Text) + ",\"par\":4,\"due\":\"" + Due + "\"}";
            string record = JsonConvert.ToString(Record.Value);
            string unsentTheirs = Played.Replace("\"theirs\":" + Failed, "\"theirs\":" + Unsent, StringComparison.Ordinal);
            return new TheoryData<DuelCall, string, string>
            {
                { DuelCall.StartDuel, "{}", "$.output.state" },
                { DuelCall.StartDuel, "{\"state\":\"open\"}", "$.output.state" },
                { DuelCall.StartDuel, "{\"state\":\"full\",\"attempt\":" + attempt + "}", "$.output.attempt" },
                { DuelCall.StartDuel, "{\"state\":\"playing\"}", "$.output.attempt" },
                { DuelCall.StartDuel, "{\"state\":\"playing\",\"attempt\":" + attempt.Replace(Hex, "a duel", StringComparison.Ordinal) + "}", "$.output.attempt.duel" },
                { DuelCall.StartDuel, "{\"state\":\"playing\",\"attempt\":" + attempt.Replace("\"first\"", "\"third\"", StringComparison.Ordinal) + "}", "$.output.attempt.seat" },
                { DuelCall.StartDuel, "{\"state\":\"playing\",\"attempt\":" + attempt.Replace(JsonConvert.ToString(PoolBoards.Board(1).Text), "\"a board\"", StringComparison.Ordinal) + "}", "$.output.attempt.text" },
                { DuelCall.StartDuel, "{\"state\":\"playing\",\"attempt\":" + attempt.Replace(Due, "2026-12-21 12:00:00Z", StringComparison.Ordinal) + "}", "$.output.attempt.due" },
                { DuelCall.StartDuel, "{\"state\":\"playing\",\"attempt\":" + attempt.Replace("\"par\":4", "\"par\":-1", StringComparison.Ordinal) + "}", "$.output.attempt.par" },
                { DuelCall.StartDuel, "{\"state\":\"playing\",\"attempt\":" + attempt.Replace("{\"duel\"", "{\"player\":\"p\",\"duel\"", StringComparison.Ordinal) + "}", "$.output.attempt.player" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"counted\"}", "$.output.verdict" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"refused\",\"refusal\":\"late\"}", "$.output.refusal" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + Waiting.Replace(Due, "yesterday", StringComparison.Ordinal) + "}", "$.output.waiting.since" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + Waiting.Replace("\"peak\":4", "\"peak\":3", StringComparison.Ordinal) + "}", "$.output.waiting.mine.peak" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + Waiting.Replace("\"won\"", "\"lost\"", StringComparison.Ordinal) + "}", "$.output.waiting.mine.end" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":{\"duel\":\"" + Hex + "\",\"outcome\":\"void\",\"mine\":" + Won + ",\"at\":\"" + Due + "\"}}", "$.output.result" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":" + Played + "}", "$.output.replay" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":" + unsentTheirs + ",\"replay\":" + record + "}", "$.output.replay" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":" + Played + ",\"replay\":\"not a record\"}", "$.output.replay" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":" + Played.Replace("\"outcome\":\"won\"", "\"outcome\":\"drawn\"", StringComparison.Ordinal) + ",\"replay\":" + record + "}", "$.output.result.outcome" },
                { DuelCall.GetDuels, "{\"provisional\":true,\"waiting\":[],\"results\":[]}", "$.output.rating" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":\"yes\",\"waiting\":[],\"results\":[]}", "$.output.provisional" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[" + string.Join(",", Enumerable.Repeat(Waiting, 4)) + "],\"results\":[]}", "$.output.waiting" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played[..^1] + ",\"new\":false}]}", "$.output.results[0].new" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played.Replace("[12,345]", "[12]", StringComparison.Ordinal) + "]}", "$.output.results[0].opponent" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played.Replace(",\"after\":1662", string.Empty, StringComparison.Ordinal) + "]}", "$.output.results[0].rating.after" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[{\"duel\":\"" + Hex + "\",\"outcome\":\"void\",\"mine\":" + Won + ",\"theirs\":" + Failed + ",\"at\":\"" + Due + "\"}]}", "$.output.results[0].theirs" },
                { DuelCall.GetDuel, "{\"state\":\"blocked\"}", "$.output.state" },
                { DuelCall.GetDuel, "{\"state\":\"replays\",\"mine\":\"not a record\"}", "$.output.mine" },
                { DuelCall.GetDuel, "{\"state\":\"unknown\",\"mine\":" + record + "}", "$.output.mine" },
                { DuelCall.BlockOpponent, "{\"state\":\"replays\"}", "$.output.state" },
                { DuelCall.BlockOpponent, "{\"state\":\"blocked\",\"duel\":\"" + Hex + "\"}", "$.output.duel" },
            };
        }

        private static IEnumerable<string> ProblemsOf(DuelCall call, string reply) => call switch
        {
            DuelCall.StartDuel => PathsOf(DuelAnswerJson.ReadStart(reply)),
            DuelCall.SubmitDuel => PathsOf(DuelAnswerJson.ReadRecordAnswer(reply)),
            DuelCall.GetDuels => PathsOf(DuelAnswerJson.ReadDuels(reply)),
            DuelCall.GetDuel => PathsOf(DuelAnswerJson.ReadReplays(reply)),
            DuelCall.BlockOpponent => PathsOf(DuelAnswerJson.ReadBlock(reply)),
            _ => throw new XunitException(call + " is no call of the duels."),
        };

        private static IEnumerable<string> PathsOf<T>(FileLoadResult<T> read)
            where T : class =>
            Assert.IsType<FileLoadResult<T>.Invalid>(read).Problems.Select(problem => problem.Path);

        /// <summary>The module's answer in Cloud Code's reply, as the phone receives it, read with the reader given.</summary>
        private static T Loaded<T>(Func<string, FileLoadResult<T>> read, object answer)
            where T : class
        {
            string reply = "{\"output\":" + JsonConvert.SerializeObject(answer) + "}";
            return read(reply) switch
            {
                FileLoadResult<T>.Loaded loaded => loaded.Value,
                FileLoadResult<T>.Invalid invalid => throw new XunitException(
                    reply + " does not read: " + string.Join("; ", invalid.Problems.Select(problem => problem.Path + " " + problem.Message))),
                var other => throw new XunitException(reply + " reads as " + other.GetType().Name + "."),
            };
        }

        /// <summary>A rated duel the player won at noon against a failed play, shown before and after its rating change.</summary>
        private static KeptDuel Kept(bool isSeen) => new(
            Duel,
            Noon,
            WonPlay,
            Option.Some(FailedPlay),
            Option.Some(new DuelOpponent("opponent-of-the-test", new LeagueName(7, 9))),
            Option.Some(new DuelRatingChange(1500, 1662)),
            isSeen);

        private static (string, DuelOutcome, string, bool, (DailyEnd, int, int), (DailyEnd, int, int), (int, int), (int, int)) PlayedShape(KeptDuel kept, DuelOutcome outcome) =>
            (kept.Duel.Hex, outcome, "2026-12-20T12:00:00Z", !kept.Seen, Shape(kept.Mine), Shape(Some(kept.Theirs)), (7, 9), (1500, 1662));

        private static (string, DuelOutcome, string, bool, (DailyEnd, int, int), (DailyEnd, int, int), (int, int), (int, int)) PlayedShape(DuelResult.Played played)
        {
            LeagueName opponent = Some(played.Opponent);
            DuelRatingChange rating = Some(played.Rating);
            return (played.Duel.Hex, played.Outcome, played.At, played.IsNew, Shape(played.Mine), Shape(played.Theirs), (opponent.First, opponent.Second), (rating.Before, rating.After));
        }

        private static (DailyEnd, int, int) Shape(DuelPlay play) =>
            play is DuelPlay.Counted counted
                ? (counted.Result.End, counted.Result.Peak.Bays.Value, counted.Result.Par.Bays.Value)
                : throw new XunitException("The play is not counted.");

        private static DuelPlay Counted(DailyEnd end, int peak, int par) =>
            new DuelPlay.Counted(new DailyResult(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(par))));

        private static DailyResult ResultOf(DuelPlay play) =>
            play is DuelPlay.Counted counted ? counted.Result : throw new XunitException("The play is not counted.");

        private static DuelId Parsed(string hex) =>
            DuelId.Parse(hex).TryGet(out DuelId? duel) ? duel : throw new XunitException(hex + " is no duel's id.");

        private static T Some<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("There is no value.");
    }
}
