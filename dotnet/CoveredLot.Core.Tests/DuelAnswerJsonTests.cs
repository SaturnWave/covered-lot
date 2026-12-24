using System;
using System.Collections.Generic;
using System.Globalization;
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
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' answers as the phone reads them from Cloud Code's replies (docs/duel-server.md). Every refusal, seat, kind
    /// and outcome has its own name, which reads back. A time reads only as a real day and a time of day to the second in UTC,
    /// written <c>yyyy-MM-ddTHH:mm:ssZ</c>. Each answer the module writes reads back to the same answer: StartDuel's and
    /// CreateFriendDuel's attempt, full and no board; JoinFriendDuel's attempt and every refusal of a code; SubmitDuel's
    /// waiting result, a friend duel's with its code, a duel ended with the first player's replay and one ended without it,
    /// and every refusal; GetDuels' rating, open attempt, waiting results and results, rated, a friend's, void and withdrawn,
    /// each opponent with the sign beside their name or with none, and with what the two have said (Q232);
    /// GetDuel's replays on their board, and unknown; BlockOpponent's blocked and unknown; and SayLine's said, with the line
    /// that stands, and unknown. Only a friend duel's waiting result holds a code, until a friend took the duel, and only a
    /// rated duel's result a change to the rating. A line and a block stand only beside an opponent, a line only in a duel both
    /// have played, and a blocked opponent's line is left out. A reply out of the contract is invalid at the path of its fault.
    /// </summary>
    public sealed class DuelAnswerJsonTests
    {
        private const string Due = "2026-12-21T12:00:00Z";
        private const string Hex = "0123456789abcdef0123456789abcdef";
        private const string Won = "{\"end\":\"won\",\"peak\":4,\"par\":4}";
        private const string Failed = "{\"end\":\"failed\",\"peak\":3,\"par\":4}";
        private const string Unsent = "{\"end\":\"unsent\"}";
        private const string Waiting = "{\"duel\":\"" + Hex + "\",\"kind\":\"rated\",\"mine\":" + Won + ",\"since\":\"" + Due + "\"}";
        private const string FriendWaiting =
            "{\"duel\":\"" + Hex + "\",\"kind\":\"friend\",\"mine\":" + Won + ",\"since\":\"" + Due + "\",\"code\":\"7KQ4MXT9\"}";
        private const string Played =
            "{\"duel\":\"" + Hex + "\",\"kind\":\"rated\",\"outcome\":\"won\",\"mine\":" + Won + ",\"theirs\":" + Failed
            + ",\"opponent\":[12,345],\"rating\":{\"before\":1500,\"after\":1662},\"at\":\"" + Due + "\"}";

        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private static readonly DuelId Duel = Parsed(Hex);

        private static readonly FriendCode Code = Some(FriendCode.Parse("7KQ4MXT9"));

        private static readonly DuelSide Player = new("player-of-the-test", Badges.Of(12, 345), DuelRatings.Start);

        private static readonly DuelSide Other = new("other-player-of-the-test", Badges.Of(7, 9), DuelRatings.Start);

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
            JoinFriendDuel,
            SubmitDuel,
            GetDuels,
            GetDuel,
            BlockOpponent,
            SayLine,
        }

        [Fact]
        public void Every_refusal_seat_kind_outcome_and_line_has_its_own_name_which_reads_back()
        {
            DuelRefusal[] refusals = Enum.GetValues<DuelRefusal>();
            DuelJoinRefusal[] joins = Enum.GetValues<DuelJoinRefusal>();
            DuelKind[] kinds = Enum.GetValues<DuelKind>();
            DuelSeat[] seats = Enum.GetValues<DuelSeat>();
            DuelOutcome[] outcomes = Enum.GetValues<DuelOutcome>();

            Assert.Equal(refusals, refusals.Select(reason => Some(DuelAnswerJson.RefusalNamed(DuelAnswerJson.NameOf(reason)))));
            Assert.Equal(joins, joins.Select(reason => Some(DuelAnswerJson.JoinRefusalNamed(DuelAnswerJson.NameOf(reason)))));
            Assert.Equal(kinds, kinds.Select(kind => Some(DuelAnswerJson.KindNamed(DuelAnswerJson.NameOf(kind)))));
            Assert.Equal(seats, seats.Select(seat => Some(DuelAnswerJson.SeatNamed(DuelAnswerJson.NameOf(seat)))));
            Assert.Equal(outcomes, outcomes.Select(outcome => Some(DuelAnswerJson.OutcomeNamed(DuelAnswerJson.NameOf(outcome)))));
            Assert.Equal(refusals.Length, refusals.Select(DuelAnswerJson.NameOf).Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(new[] { "unknown-code", "own-code", "taken", "expired", "attempt-open" }, joins.Select(DuelAnswerJson.NameOf));
            Assert.Equal(new[] { "rated", "friend" }, kinds.Select(DuelAnswerJson.NameOf));
            Assert.Equal(new[] { "first", "second" }, seats.Select(DuelAnswerJson.NameOf));
            Assert.Equal(new[] { "won", "drawn", "lost" }, outcomes.Select(DuelAnswerJson.NameOf));
            Assert.Equal(Enum.GetValues<DuelLine>(), DuelAnswerJson.Lines);
            Assert.Equal(DuelAnswerJson.Lines, DuelAnswerJson.Lines.Select(line => Some(DuelAnswerJson.LineNamed(DuelAnswerJson.NameOf(line)))));
            Assert.Equal(new[] { "well-played", "good-duel", "tough-lot", "that-was-tight", "thanks", "again-soon" }, DuelAnswerJson.Lines.Select(DuelAnswerJson.NameOf));
            Assert.False(DuelAnswerJson.LineNamed("so close").HasValue);
            Assert.False(DuelAnswerJson.RefusalNamed("late").HasValue);
            Assert.False(DuelAnswerJson.JoinRefusalNamed("too-late").HasValue);
            Assert.False(DuelAnswerJson.KindNamed("Friend").HasValue);
            Assert.False(DuelAnswerJson.SeatNamed("First").HasValue);
            Assert.False(DuelAnswerJson.OutcomeNamed(DuelAnswerJson.VoidOutcome).HasValue);
            Assert.False(DuelAnswerJson.OutcomeNamed(DuelAnswerJson.WithdrawnOutcome).HasValue);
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

        [Theory]
        [InlineData("1970-01-01T00:00:00Z", 0L)]
        [InlineData("1970-01-02T00:00:01Z", 86401L)]
        [InlineData("2026-12-21T12:34:56Z", 1797856496L)]
        [InlineData("2024-02-29T23:59:59Z", 1709251199L)]
        public void A_time_names_its_moment(string text, long unixSeconds)
        {
            Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture), text);
            Assert.Equal(Option.Some(new UtcInstant(unixSeconds)), DuelAnswerJson.InstantOf(text));
        }

        [Theory]
        [InlineData("1969-12-31T23:59:59Z")]
        [InlineData("2026-12-21T24:00:00Z")]
        [InlineData("2026-12-21")]
        [InlineData("")]
        public void A_text_that_is_no_time_or_a_time_before_1970_names_no_moment(string text) =>
            Assert.False(DuelAnswerJson.InstantOf(text).HasValue);

        [Fact]
        public void StartDuel_s_and_CreateFriendDuel_s_answers_read_back_as_the_module_wrote_them()
        {
            PoolBoard board = PoolBoards.Board(1);
            DuelState taken = Some(Sent(DuelState.OpenedRated(Player, Noon)).TakenBy(Other, Noon));
            DuelState created = DuelState.OpenedForFriend(Code, Player, Noon);

            DuelAttempt attempt = Assert.IsType<DuelStartAnswer.Playing>(
                Loaded(DuelAnswerJson.ReadStart, StartDuelAnswer.Playing(DuelAttemptAnswer.Of(StoredOn(board, taken), DuelSeat.Second)))).Attempt;
            DuelAttempt friend = Assert.IsType<DuelStartAnswer.Playing>(
                Loaded(DuelAnswerJson.ReadStart, StartDuelAnswer.Playing(DuelAttemptAnswer.Of(StoredOn(board, created), DuelSeat.First)))).Attempt;

            Assert.Equal(Hex, attempt.Board.Duel.Hex);
            Assert.Equal(board.Text, attempt.Board.Text);
            Assert.Equal(board.Par.Bays.Value, attempt.Board.Par.Bays.Value);
            Assert.Equal(
                (DuelLevel.PackOf(Duel), DuelLevel.LevelOf(Duel), board.Fingerprint.Hex),
                (attempt.Board.Level.Pack, attempt.Board.Level.Level, attempt.Board.Level.Fingerprint.Hex));
            Assert.Equal((DuelKind.Rated, DuelSeat.Second, Due), (attempt.Kind, attempt.Seat, attempt.Due));
            Assert.Equal((DuelKind.Friend, DuelSeat.First, Due), (friend.Kind, friend.Seat, friend.Due));
            Assert.IsType<DuelStartAnswer.Full>(Loaded(DuelAnswerJson.ReadStart, StartDuelAnswer.Full()));
            Assert.IsType<DuelStartAnswer.NoBoard>(Loaded(DuelAnswerJson.ReadStart, StartDuelAnswer.NoBoard()));
        }

        [Fact]
        public void JoinFriendDuel_s_answers_read_back_as_the_module_wrote_them()
        {
            PoolBoard board = PoolBoards.Board(1);
            DuelState taken = Some(Sent(DuelState.OpenedForFriend(Code, Player, Noon)).TakenBy(Other, Noon));

            DuelAttempt attempt = Assert.IsType<DuelJoinAnswer.Playing>(
                Loaded(DuelAnswerJson.ReadJoin, JoinFriendDuelAnswer.Playing(DuelAttemptAnswer.Of(StoredOn(board, taken), DuelSeat.Second)))).Attempt;

            Assert.Equal(
                (Hex, board.Text, DuelKind.Friend, DuelSeat.Second, Due),
                (attempt.Board.Duel.Hex, attempt.Board.Text, attempt.Kind, attempt.Seat, attempt.Due));
            foreach (DuelJoinRefusal reason in Enum.GetValues<DuelJoinRefusal>())
            {
                Assert.Equal(reason, Assert.IsType<DuelJoinAnswer.Refused>(Loaded(DuelAnswerJson.ReadJoin, JoinFriendDuelAnswer.Refused(reason))).Reason);
            }
        }

        [Fact]
        public void Only_a_duel_with_an_attempt_open_gives_an_attempt_s_answer()
        {
            DuelState waiting = Sent(DuelState.OpenedRated(Player, Noon));

            Assert.Throws<ArgumentException>(() => DuelAttemptAnswer.Of(StoredOn(PoolBoards.Board(1), waiting), DuelSeat.First));
        }

        [Fact]
        public void SubmitDuel_s_answers_read_back_as_the_module_wrote_them()
        {
            DuelState waitingState = Sent(DuelState.OpenedRated(Player, Noon));
            DuelState friendState = Sent(DuelState.OpenedForFriend(Code, Player, Noon));
            KeptDuel kept = Kept(isSeen: false);
            KeptDuel conceded = Kept(isSeen: true) with { Theirs = Option.Some<DuelPlay>(new DuelPlay.Unsent()) };

            DuelWaiting waiting = Assert.IsType<DuelRecordAnswer.Waiting>(
                Loaded(DuelAnswerJson.ReadRecordAnswer, SubmitDuelAnswer.Waited(DuelWaitingAnswer.Of(Duel, waitingState)))).Result;
            DuelWaiting friendWaiting = Assert.IsType<DuelRecordAnswer.Waiting>(
                Loaded(DuelAnswerJson.ReadRecordAnswer, SubmitDuelAnswer.Waited(DuelWaitingAnswer.Of(Duel, friendState)))).Result;
            DuelRecordAnswer.Ended ended = Assert.IsType<DuelRecordAnswer.Ended>(
                Loaded(DuelAnswerJson.ReadRecordAnswer, SubmitDuelAnswer.Ended(DuelResultAnswer.Of(kept, DuelRecord.New), Option.Some(Record.Value))));
            DuelRecordAnswer.Ended unanswered = Assert.IsType<DuelRecordAnswer.Ended>(
                Loaded(DuelAnswerJson.ReadRecordAnswer, SubmitDuelAnswer.Ended(DuelResultAnswer.Of(conceded, DuelRecord.New), Option.None<string>())));

            Assert.Equal(
                (Hex, DuelKind.Rated, "2026-12-20T12:00:00Z", (DailyEnd.Won, 4, 4)),
                (waiting.Duel.Hex, waiting.Kind, waiting.Since, Shape(waiting.Mine)));
            Assert.False(waiting.Code.HasValue);
            Assert.Equal((Hex, DuelKind.Friend, Code), (friendWaiting.Duel.Hex, friendWaiting.Kind, Some(friendWaiting.Code)));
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
            DuelState waitingState = Some(DuelState.OpenedRated(Player, Noon).SentBy(DuelSeat.First, ResultOf(FailedPlay), Noon));
            DuelState friendTaken = Some(Sent(DuelState.OpenedForFriend(Code, Player, Noon)).TakenBy(Other, Noon));
            KeptDuel kept = Kept(isSeen: false);
            KeptDuel friend = Kept(isSeen: true) with
            {
                Duel = Parsed(new string('e', DuelId.Length)), Kind = DuelKind.Friend, Rating = Option.None<DuelRatingChange>(),
                Opponent = Option.Some(new DuelOpponent("friend-of-the-test", Badges.Of(4, 4))),
            };
            KeptDuel voided = new(
                Parsed(new string('f', DuelId.Length)), DuelKind.Friend, DuelStage.Unanswered, Noon, WonPlay, Option.None<DuelPlay>(),
                Option.None<DuelOpponent>(), Option.None<DuelRatingChange>(), Seen: true);
            KeptDuel withdrawn = new(
                Parsed(new string('d', DuelId.Length)), DuelKind.Rated, DuelStage.Withdrawn, Noon, new DuelPlay.Unsent(), Option.None<DuelPlay>(),
                Option.None<DuelOpponent>(), Option.None<DuelRatingChange>(), Seen: false);
            var answer = new GetDuelsAnswer(
                1662,
                isProvisional: false,
                DuelAttemptAnswer.Of(StoredOn(board, DuelState.OpenedForFriend(Code, Player, Noon)), DuelSeat.First),
                new[] { DuelWaitingAnswer.Of(Duel, waitingState), DuelWaitingAnswer.Of(Duel, friendTaken) },
                new[] { kept, friend, voided, withdrawn }.Select(result => DuelResultAnswer.Of(result, DuelRecord.New)).ToList());

            DuelsAnswer read = Loaded(DuelAnswerJson.ReadDuels, answer);
            DuelsAnswer fresh = Loaded(DuelAnswerJson.ReadDuels, new GetDuelsAnswer(1500, isProvisional: true, null, Array.Empty<DuelWaitingAnswer>(), Array.Empty<DuelResultAnswer>()));

            Assert.Equal((1662, false), (read.Rating, read.IsProvisional));
            DuelAttempt open = Some(read.Open);
            Assert.Equal(
                (Hex, DuelKind.Friend, DuelSeat.First, Due, board.Text),
                (open.Board.Duel.Hex, open.Kind, open.Seat, open.Due, open.Board.Text));
            Assert.Equal(new[] { DuelKind.Rated, DuelKind.Friend }, read.Waiting.Select(waiting => waiting.Kind));
            Assert.Equal(
                (Hex, "2026-12-20T12:00:00Z", (DailyEnd.Failed, 3, 4)),
                (read.Waiting[0].Duel.Hex, read.Waiting[0].Since, Shape(read.Waiting[0].Mine)));
            Assert.All(read.Waiting, waiting => Assert.False(waiting.Code.HasValue));
            Assert.Equal(new[] { DuelKind.Rated, DuelKind.Friend, DuelKind.Friend, DuelKind.Rated }, read.Results.Select(result => result.Kind));
            DuelResult.Played friendRead = Assert.IsType<DuelResult.Played>(read.Results[1]);
            Assert.Equal((false, Option.Some(Badges.Of(4, 4))), (friendRead.Rating.HasValue, friendRead.Opponent));
            Assert.Equal(PlayedShape(kept, DuelOutcome.Won), PlayedShape(Assert.IsType<DuelResult.Played>(read.Results[0])));
            DuelResult.Voided voidRead = Assert.IsType<DuelResult.Voided>(read.Results[2]);
            Assert.Equal((new string('f', DuelId.Length), "2026-12-20T12:00:00Z", false, (DailyEnd.Won, 4, 4)), (voidRead.Duel.Hex, voidRead.At, voidRead.IsNew, Shape(voidRead.Mine)));
            DuelResult.Withdrawn withdrawnRead = Assert.IsType<DuelResult.Withdrawn>(read.Results[3]);
            Assert.Equal((new string('d', DuelId.Length), "2026-12-20T12:00:00Z", true), (withdrawnRead.Duel.Hex, withdrawnRead.At, withdrawnRead.IsNew));
            Assert.IsType<DuelPlay.Unsent>(withdrawnRead.Mine);
            Assert.Equal((1500, true, false, 0, 0), (fresh.Rating, fresh.IsProvisional, fresh.Open.HasValue, fresh.Waiting.Count, fresh.Results.Count));
        }

        [Fact]
        public void A_result_tells_what_the_two_have_said_and_of_a_blocked_opponent_that_they_are_blocked_in_place_of_their_line()
        {
            KeptDuel talked = Kept(isSeen: true) with { Said = Option.Some(DuelLine.ToughLot), Heard = Option.Some(DuelLine.Thanks) };
            DuelRecord blocking = DuelRecord.New.Blocking("opponent-of-the-test");

            DuelResult.Played silent = ResultOf(Kept(isSeen: true), DuelRecord.New);
            DuelResult.Played both = ResultOf(talked, DuelRecord.New);
            DuelResult.Played blocked = ResultOf(talked, blocking);

            Assert.Equal((Option.None<DuelLine>(), Option.None<DuelLine>(), false), TalkOf(silent));
            Assert.Equal((Option.Some(DuelLine.ToughLot), Option.Some(DuelLine.Thanks), false), TalkOf(both));
            Assert.Equal((Option.Some(DuelLine.ToughLot), Option.None<DuelLine>(), true), TalkOf(blocked));
        }

        [Fact]
        public void SayLine_s_answers_read_back_as_the_module_wrote_them()
        {
            Assert.All(DuelAnswerJson.Lines, line => Assert.Equal(
                line, Assert.IsType<DuelSayAnswer.Said>(Loaded(DuelAnswerJson.ReadSay, SayLineAnswer.Said(line))).Line));
            Assert.IsType<DuelSayAnswer.Unknown>(Loaded(DuelAnswerJson.ReadSay, SayLineAnswer.Unknown()));
        }

        [Fact]
        public void GetDuel_s_and_BlockOpponent_s_answers_read_back_as_the_module_wrote_them()
        {
            PoolBoard board = PoolBoards.Board(1);
            DuelReplaysAnswer.Replays both = Assert.IsType<DuelReplaysAnswer.Replays>(
                Loaded(DuelAnswerJson.ReadReplays, GetDuelAnswer.Replays(board, Option.Some(Record.Value), Option.Some(Record.Value))));
            DuelReplaysAnswer.Replays mine = Assert.IsType<DuelReplaysAnswer.Replays>(
                Loaded(DuelAnswerJson.ReadReplays, GetDuelAnswer.Replays(board, Option.Some(Record.Value), Option.None<string>())));

            Assert.Equal((board.Text, board.Par.Bays.Value), (both.Text, both.Par.Bays.Value));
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
            string attempt = "{\"duel\":\"" + Hex + "\",\"kind\":\"rated\",\"seat\":\"first\",\"text\":" + JsonConvert.ToString(PoolBoards.Board(1).Text) + ",\"par\":4,\"due\":\"" + Due + "\"}";
            string record = JsonConvert.ToString(Record.Value);
            string board = "\"text\":" + JsonConvert.ToString(PoolBoards.Board(1).Text) + ",\"par\":4";
            string unsentTheirs = Played.Replace("\"theirs\":" + Failed, "\"theirs\":" + Unsent, StringComparison.Ordinal);
            string friendPlayed = Played.Replace("\"rated\"", "\"friend\"", StringComparison.Ordinal);
            string unratedPlayed = Played.Replace("\"rating\":{\"before\":1500,\"after\":1662},", string.Empty, StringComparison.Ordinal);
            string alone = Played.Replace("\"opponent\":[12,345],", string.Empty, StringComparison.Ordinal);
            string With(string result, string member) => result.Replace("\"rating\"", member + ",\"rating\"", StringComparison.Ordinal);
            string Results(string result) => "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + result + "]}";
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
                { DuelCall.StartDuel, "{\"state\":\"playing\",\"attempt\":" + attempt.Replace("\"rated\"", "\"ranked\"", StringComparison.Ordinal) + "}", "$.output.attempt.kind" },
                { DuelCall.StartDuel, "{\"state\":\"playing\",\"attempt\":" + attempt.Replace("\"kind\":\"rated\",", string.Empty, StringComparison.Ordinal) + "}", "$.output.attempt.kind" },
                { DuelCall.JoinFriendDuel, "{}", "$.output.state" },
                { DuelCall.JoinFriendDuel, "{\"state\":\"full\"}", "$.output.state" },
                { DuelCall.JoinFriendDuel, "{\"state\":\"playing\"}", "$.output.attempt" },
                { DuelCall.JoinFriendDuel, "{\"state\":\"refused\"}", "$.output.refusal" },
                { DuelCall.JoinFriendDuel, "{\"state\":\"refused\",\"refusal\":\"too-late\"}", "$.output.refusal" },
                { DuelCall.JoinFriendDuel, "{\"state\":\"refused\",\"refusal\":\"taken\",\"attempt\":" + attempt + "}", "$.output.attempt" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"counted\"}", "$.output.verdict" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"refused\",\"refusal\":\"late\"}", "$.output.refusal" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + Waiting.Replace(Due, "yesterday", StringComparison.Ordinal) + "}", "$.output.waiting.since" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + Waiting.Replace("\"peak\":4", "\"peak\":3", StringComparison.Ordinal) + "}", "$.output.waiting.mine.peak" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + Waiting.Replace("\"won\"", "\"lost\"", StringComparison.Ordinal) + "}", "$.output.waiting.mine.end" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + Waiting.Replace("\"rated\"", "\"ranked\"", StringComparison.Ordinal) + "}", "$.output.waiting.kind" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + FriendWaiting.Replace("\"friend\"", "\"rated\"", StringComparison.Ordinal) + "}", "$.output.waiting.code" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + FriendWaiting.Replace("7KQ4MXT9", "7KQ4MXT0", StringComparison.Ordinal) + "}", "$.output.waiting.code" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"waiting\",\"waiting\":" + FriendWaiting.Replace("\"7KQ4MXT9\"", "7", StringComparison.Ordinal) + "}", "$.output.waiting.code" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":{\"duel\":\"" + Hex + "\",\"kind\":\"rated\",\"outcome\":\"void\",\"mine\":" + Won + ",\"at\":\"" + Due + "\"}}", "$.output.result" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":{\"duel\":\"" + Hex + "\",\"kind\":\"rated\",\"outcome\":\"withdrawn\",\"mine\":" + Won + ",\"at\":\"" + Due + "\"}}", "$.output.result" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":" + Played + "}", "$.output.replay" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":" + unsentTheirs + ",\"replay\":" + record + "}", "$.output.replay" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":" + Played + ",\"replay\":\"not a record\"}", "$.output.replay" },
                { DuelCall.SubmitDuel, "{\"verdict\":\"ended\",\"result\":" + Played.Replace("\"outcome\":\"won\"", "\"outcome\":\"drawn\"", StringComparison.Ordinal) + ",\"replay\":" + record + "}", "$.output.result.outcome" },
                { DuelCall.GetDuels, "{\"provisional\":true,\"waiting\":[],\"results\":[]}", "$.output.rating" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":\"yes\",\"waiting\":[],\"results\":[]}", "$.output.provisional" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[" + string.Join(",", Enumerable.Repeat(Waiting, 4)) + "],\"results\":[]}", "$.output.waiting" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played[..^1] + ",\"new\":false}]}", "$.output.results[0].new" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played.Replace("[12,345]", "[12]", StringComparison.Ordinal) + "]}", "$.output.results[0].opponent" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played.Replace("[12,345]", "[12,345],\"opponent-sign\":\"dog\"", StringComparison.Ordinal) + "]}", "$.output.results[0].opponent-sign" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played.Replace("[12,345]", "[12,345],\"opponent-sign\":\"none\"", StringComparison.Ordinal) + "]}", "$.output.results[0].opponent-sign" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played.Replace("\"opponent\":[12,345]", "\"opponent-sign\":\"cup\"", StringComparison.Ordinal) + "]}", "$.output.results[0].opponent-sign" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played.Replace(",\"after\":1662", string.Empty, StringComparison.Ordinal) + "]}", "$.output.results[0].rating.after" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[{\"duel\":\"" + Hex + "\",\"kind\":\"friend\",\"outcome\":\"void\",\"mine\":" + Won + ",\"theirs\":" + Failed + ",\"at\":\"" + Due + "\"}]}", "$.output.results[0].theirs" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[{\"duel\":\"" + Hex + "\",\"kind\":\"rated\",\"outcome\":\"withdrawn\",\"mine\":" + Unsent + ",\"opponent\":[12,345],\"at\":\"" + Due + "\"}]}", "$.output.results[0].opponent" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + friendPlayed + "]}", "$.output.results[0].rating" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + unratedPlayed + "]}", "$.output.results[0].rating" },
                { DuelCall.GetDuels, "{\"rating\":1500,\"provisional\":true,\"waiting\":[],\"results\":[" + Played.Replace("\"kind\":\"rated\",", string.Empty, StringComparison.Ordinal) + "]}", "$.output.results[0].kind" },
                { DuelCall.GetDuels, Results(With(Played, "\"said\":\"so close\"")), "$.output.results[0].said" },
                { DuelCall.GetDuels, Results(With(Played, "\"heard\":7")), "$.output.results[0].heard" },
                { DuelCall.GetDuels, Results(With(Played, "\"blocked\":false")), "$.output.results[0].blocked" },
                { DuelCall.GetDuels, Results(With(Played, "\"heard\":\"thanks\",\"blocked\":true")), "$.output.results[0].heard" },
                { DuelCall.GetDuels, Results(With(alone, "\"said\":\"thanks\"")), "$.output.results[0].said" },
                { DuelCall.GetDuels, Results(With(alone, "\"heard\":\"thanks\"")), "$.output.results[0].heard" },
                { DuelCall.GetDuels, Results(With(alone, "\"blocked\":true")), "$.output.results[0].blocked" },
                { DuelCall.GetDuels, Results(With(unsentTheirs, "\"said\":\"thanks\"")), "$.output.results[0].said" },
                { DuelCall.GetDuels, Results(With(unsentTheirs, "\"heard\":\"thanks\"")), "$.output.results[0].heard" },
                { DuelCall.SayLine, "{}", "$.output.state" },
                { DuelCall.SayLine, "{\"state\":\"blocked\"}", "$.output.state" },
                { DuelCall.SayLine, "{\"state\":\"said\"}", "$.output.line" },
                { DuelCall.SayLine, "{\"state\":\"said\",\"line\":\"so close\"}", "$.output.line" },
                { DuelCall.SayLine, "{\"state\":\"unknown\",\"line\":\"thanks\"}", "$.output.line" },
                { DuelCall.GetDuel, "{\"state\":\"blocked\"}", "$.output.state" },
                { DuelCall.GetDuel, "{\"state\":\"replays\"," + board + ",\"mine\":\"not a record\"}", "$.output.mine" },
                { DuelCall.GetDuel, "{\"state\":\"replays\"," + board.Replace(",\"par\":4", string.Empty, StringComparison.Ordinal) + ",\"mine\":" + record + "}", "$.output.par" },
                { DuelCall.GetDuel, "{\"state\":\"replays\",\"text\":\"a board\",\"par\":4,\"mine\":" + record + "}", "$.output.text" },
                { DuelCall.GetDuel, "{\"state\":\"unknown\"," + board.Replace(",\"par\":4", string.Empty, StringComparison.Ordinal) + "}", "$.output.text" },
                { DuelCall.GetDuel, "{\"state\":\"unknown\",\"mine\":" + record + "}", "$.output.mine" },
                { DuelCall.BlockOpponent, "{\"state\":\"replays\"}", "$.output.state" },
                { DuelCall.BlockOpponent, "{\"state\":\"blocked\",\"duel\":\"" + Hex + "\"}", "$.output.duel" },
            };
        }

        private static IEnumerable<string> ProblemsOf(DuelCall call, string reply) => call switch
        {
            DuelCall.StartDuel => PathsOf(DuelAnswerJson.ReadStart(reply)),
            DuelCall.JoinFriendDuel => PathsOf(DuelAnswerJson.ReadJoin(reply)),
            DuelCall.SubmitDuel => PathsOf(DuelAnswerJson.ReadRecordAnswer(reply)),
            DuelCall.GetDuels => PathsOf(DuelAnswerJson.ReadDuels(reply)),
            DuelCall.GetDuel => PathsOf(DuelAnswerJson.ReadReplays(reply)),
            DuelCall.BlockOpponent => PathsOf(DuelAnswerJson.ReadBlock(reply)),
            DuelCall.SayLine => PathsOf(DuelAnswerJson.ReadSay(reply)),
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

        /// <summary>The duel once its first player sent a win, at the moment they opened it.</summary>
        private static DuelState Sent(DuelState opened) => Some(opened.SentBy(DuelSeat.First, ResultOf(WonPlay), Noon));

        /// <summary>The test's duel on the board in the state, as a call reads it.</summary>
        private static StoredDuel StoredOn(PoolBoard board, DuelState state) =>
            new(Duel, new Stored<DuelState>(state, "lock-of-the-test"), board, Option.None<string>(), Option.None<string>());

        /// <summary>A rated duel the player won at noon against a failed play, shown before and after its rating change.</summary>
        private static KeptDuel Kept(bool isSeen) => new(
            Duel,
            DuelKind.Rated,
            DuelStage.Ended,
            Noon,
            WonPlay,
            Option.Some(FailedPlay),
            Option.Some(new DuelOpponent("opponent-of-the-test", Badges.Of(7, 9, PlayerSign.Snail))),
            Option.Some(new DuelRatingChange(1500, 1662)),
            isSeen);

        private static (string, DuelOutcome, string, bool, (DailyEnd, int, int), (DailyEnd, int, int), PlayerBadge, (int, int)) PlayedShape(KeptDuel kept, DuelOutcome outcome) =>
            (kept.Duel.Hex, outcome, "2026-12-20T12:00:00Z", !kept.Seen, Shape(kept.Mine), Shape(Some(kept.Theirs)), Badges.Of(7, 9, PlayerSign.Snail), (1500, 1662));

        private static (string, DuelOutcome, string, bool, (DailyEnd, int, int), (DailyEnd, int, int), PlayerBadge, (int, int)) PlayedShape(DuelResult.Played played)
        {
            DuelRatingChange rating = Some(played.Rating);
            return (played.Duel.Hex, played.Outcome, played.At, played.IsNew, Shape(played.Mine), Shape(played.Theirs), Some(played.Opponent), (rating.Before, rating.After));
        }

        /// <summary>The kept result as the phone reads it from an answer to the record's player.</summary>
        private static DuelResult.Played ResultOf(KeptDuel kept, DuelRecord record) => Assert.IsType<DuelResult.Played>(Assert.Single(
            Loaded(DuelAnswerJson.ReadDuels, new GetDuelsAnswer(1500, isProvisional: true, null, Array.Empty<DuelWaitingAnswer>(), new[] { DuelResultAnswer.Of(kept, record) })).Results));

        private static (Option<DuelLine> Said, Option<DuelLine> Heard, bool IsBlocked) TalkOf(DuelResult.Played played) =>
            (played.Talk.Said, played.Talk.Heard, played.Talk.IsBlocked);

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
