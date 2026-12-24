using System;
using System.Linq;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's duels as the phone keeps them (DuelBookJson), format 1: a book with every kind of result, and with a try
    /// that is open or has ended, is written and read back to the same text, and a text with anything else in it is no book, at
    /// the path of its fault.
    /// </summary>
    public sealed class DuelBookJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-duels\",\"formatVersion\":1,\"pageSeen\":true,";
        private const string Nothing = "\"results\":[],\"waiting\":[]";
        private const string Win = "{\"end\":\"won\",\"par\":3,\"peak\":3}";
        private const string Fail = "{\"end\":\"failed\",\"par\":3,\"peak\":5}";
        private const string Unsent = "{\"end\":\"unsent\"}";
        private const string At = "\"at\":\"2026-12-20T12:00:00Z\"";
        private const string One = "\"duel\":\"00000000000000000000000000000001\"";
        private const string Two = "\"duel\":\"00000000000000000000000000000002\"";

        private const string RatedWaits = "{" + One + ",\"kind\":\"rated\",\"mine\":" + Win + ",\"since\":\"2026-12-20T12:00:00Z\"}";
        private const string FriendWaits = "{\"code\":\"7KQ4MXT9\"," + Two + ",\"kind\":\"friend\",\"mine\":" + Fail + ",\"since\":\"2026-12-20T12:00:00Z\"}";
        private const string Won = "{" + At + "," + One + ",\"kind\":\"rated\",\"mine\":" + Win + ",\"new\":true,\"opponent\":[12,345],\"opponent-sign\":\"cup\","
            + "\"outcome\":\"won\",\"rating\":{\"after\":1662,\"before\":1500},\"theirs\":" + Fail + "}";
        private const string DrawnWithNoName = "{" + At + "," + Two + ",\"kind\":\"rated\",\"mine\":" + Win + ",\"outcome\":\"drawn\","
            + "\"rating\":{\"after\":1500,\"before\":1500},\"theirs\":" + Win + "}";
        private const string FriendLost = "{" + At + "," + Two + ",\"kind\":\"friend\",\"mine\":" + Fail + ",\"opponent\":[1,2],\"outcome\":\"lost\",\"theirs\":" + Win + "}";
        private const string Heard = "{" + At + "," + One + ",\"heard\":\"again-soon\",\"kind\":\"friend\",\"mine\":" + Fail + ",\"opponent\":[1,2],"
            + "\"outcome\":\"lost\",\"said\":\"well-played\",\"theirs\":" + Win + "}";
        private const string Blocked = "{" + At + "," + Two + ",\"blocked\":true,\"kind\":\"friend\",\"mine\":" + Fail + ",\"opponent\":[1,2],"
            + "\"outcome\":\"lost\",\"said\":\"thanks\",\"theirs\":" + Win + "}";
        private const string Voided = "{" + At + "," + One + ",\"kind\":\"rated\",\"mine\":" + Win + ",\"outcome\":\"void\"}";
        private const string Withdrawn = "{" + At + "," + Two + ",\"kind\":\"rated\",\"mine\":" + Unsent + ",\"new\":true,\"outcome\":\"withdrawn\"}";

        private const string Due = "2026-12-21T12:00:00Z";

        private static readonly PoolBoard Board = PoolBoards.WithACover();

        [Fact]
        public void A_new_player_s_book_holds_nothing()
        {
            const string Expected = "{\"format\":\"covered-lot-duels\",\"formatVersion\":1,\"pageSeen\":false," + Nothing + "}";

            AssertSame(Expected, DuelBookJson.Write(DuelBook.Empty));
        }

        [Theory]
        [InlineData(Nothing + "}")]
        [InlineData(Nothing + ",\"rating\":1500,\"provisional\":true}")]
        [InlineData(Nothing + ",\"rating\":1586,\"provisional\":false}")]
        [InlineData("\"results\":[],\"waiting\":[" + RatedWaits + "," + FriendWaits + "]}")]
        [InlineData("\"results\":[" + Won + "," + DrawnWithNoName + "],\"waiting\":[]}")]
        [InlineData("\"results\":[" + FriendLost + "," + Voided + "],\"waiting\":[]}")]
        [InlineData("\"results\":[" + Withdrawn + "],\"waiting\":[" + RatedWaits + "]}")]
        [InlineData("\"results\":[" + Heard + "," + Blocked + "],\"waiting\":[]}")]
        [InlineData("\"newLines\":[\"00000000000000000000000000000001\"],\"results\":[" + Heard + "],\"waiting\":[]}")]
        [InlineData("\"linesOff\":true," + Nothing + "}")]
        public void A_kept_book_reads_back_to_the_same_text(string members) => AssertSame(Head + members, DuelBookJson.Write(Loaded(Head + members)));

        [Fact]
        public void A_read_book_holds_what_its_text_says()
        {
            DuelBook book = Loaded(Head + "\"rating\":1662,\"provisional\":true,\"results\":[" + Won + "," + Withdrawn + "],\"waiting\":[" + FriendWaits + "]}");

            Assert.True(book.PageSeen);
            Assert.True(book.Rating.TryGet(out ShownRating rating));
            Assert.Equal((1662, true), (rating.Points, rating.IsProvisional));
            DuelWaiting waiting = Assert.Single(book.Waiting);
            Assert.Equal((DuelKind.Friend, "7KQ4MXT9"), (waiting.Kind, waiting.Code.TryGet(out FriendCode? code) ? code.Text : "none"));
            DuelResult.Played won = Assert.IsType<DuelResult.Played>(book.Results[0]);
            Assert.Equal((DuelOutcome.Won, true, Option.Some(Badges.Of(12, 345, PlayerSign.Cup))), (won.Outcome, won.IsNew, won.Opponent));
            Assert.IsType<DuelPlay.Unsent>(Assert.IsType<DuelResult.Withdrawn>(book.Results[1]).Mine);
            Assert.False(book.Try.HasValue);
        }

        [Fact]
        public void A_read_book_holds_what_the_two_have_said_whose_line_is_new_and_the_switch_for_them()
        {
            DuelBook on = Loaded(Head + "\"newLines\":[\"00000000000000000000000000000001\"],\"results\":[" + Heard + "," + Blocked + "],\"waiting\":[]}");
            DuelBook off = Loaded(Head + "\"linesOff\":true," + Nothing + "}");

            DuelTalk heard = Assert.IsType<DuelResult.Played>(on.Results[0]).Talk;
            DuelTalk blocked = Assert.IsType<DuelResult.Played>(on.Results[1]).Talk;
            Assert.Equal((Option.Some(DuelLine.WellPlayed), Option.Some(DuelLine.AgainSoon), false), (heard.Said, heard.Heard, heard.IsBlocked));
            Assert.Equal((Option.Some(DuelLine.Thanks), Option.None<DuelLine>(), true), (blocked.Said, blocked.Heard, blocked.IsBlocked));
            Assert.Equal(on.Results[0].Duel, Assert.Single(on.NewLines));
            Assert.Equal((LinesSwitch.On, LinesSwitch.Off), (on.Lines, off.Lines));
            Assert.Empty(off.NewLines);
        }

        [Fact]
        public void An_open_try_reads_back_with_its_moves_and_its_marks()
        {
            DuelLot lot = Lot();
            var session = new GameSession(lot.Entry, PlayMode.Competitive, new ManualClock(0), _ => { });
            LotPlays.PlayTheFirst(2, session);
            JObject book = BookWith(new JObject
            {
                ["state"] = "open",
                ["attempt"] = Attempt(),
                ["record"] = RecordJson.Write(lot.RecordOf(session.Kept.Actions), ExitJson.Instance),
                ["pencil"] = new JArray(Enumerable.Range(0, lot.Entry.Level.VehicleCount).Select(vehicle => vehicle == 3 ? 6 : 0)),
            });

            DuelBook read = Loaded(TextOf(book));

            DuelTry.Open open = Assert.IsType<DuelTry.Open>(read.Try.TryGet(out DuelTry? own) ? own : null);
            Assert.Equal(session.Kept.Actions, open.SoFar.Actions);
            Assert.Equal(new[] { new ColourId(1), new ColourId(2) }, open.SoFar.Marks[3].Colours);
            Assert.Equal((lot.Duel, DuelKind.Rated, DuelSeat.Second, Due), (open.Duel, open.Lot.Attempt.Kind, open.Lot.Attempt.Seat, open.Lot.Attempt.Due));
            Assert.Equal(Board.Par, open.Lot.Entry.PeakPar);
            AssertSame(TextOf(book), DuelBookJson.Write(read));
        }

        [Fact]
        public void An_ended_try_reads_back_with_its_record_and_its_result()
        {
            JObject book = BookWith(EndedTry());

            DuelBook read = Loaded(TextOf(book));

            DuelTry.Ended ended = Assert.IsType<DuelTry.Ended>(read.Try.TryGet(out DuelTry? own) ? own : null);
            Assert.Equal((DailyEnd.Won, Board.Par.Bays, Board.Par), (ended.Result.End, ended.Result.Peak.Bays, ended.Result.Par));
            Assert.Equal(PlayMode.Competitive, ended.Record.Mode);
            AssertSame(TextOf(book), DuelBookJson.Write(read));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-league\",\"formatVersion\":1,\"pageSeen\":true," + Nothing + "}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-duels\",\"formatVersion\":2,\"pageSeen\":true," + Nothing + "}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-duels\",\"formatVersion\":1," + Nothing + "}", "$.pageSeen")]
        [InlineData(Head + "\"waiting\":[]}", "$.results")]
        [InlineData(Head + "\"results\":[]}", "$.waiting")]
        [InlineData(Head + Nothing + ",\"more\":1}", "$.more")]
        [InlineData(Head + Nothing + ",\"rating\":1500}", "$.provisional")]
        [InlineData(Head + Nothing + ",\"provisional\":true}", "$.rating")]
        [InlineData(Head + Nothing + ",\"rating\":-1,\"provisional\":true}", "$.rating")]
        [InlineData(Head + "\"results\":[],\"waiting\":[{\"kind\":\"rated\",\"mine\":" + Win + ",\"since\":\"2026-12-20T12:00:00Z\"}]}", "$.waiting[0].duel")]
        [InlineData(Head + "\"results\":[{" + At + "," + One + ",\"kind\":\"rated\",\"mine\":" + Win + ",\"outcome\":\"lost\"}],\"waiting\":[]}", "$.results[0].theirs")]
        [InlineData(Head + Nothing + ",\"linesOff\":false}", "$.linesOff")]
        [InlineData(Head + Nothing + ",\"newLines\":1}", "$.newLines")]
        [InlineData(Head + Nothing + ",\"newLines\":[1]}", "$.newLines")]
        [InlineData(Head + "\"newLines\":[\"00000000000000000000000000000002\"],\"results\":[" + Heard + "," + Blocked + "],\"waiting\":[]}", "$.newLines")]
        [InlineData(Head + "\"newLines\":[\"00000000000000000000000000000001\",\"00000000000000000000000000000001\"],\"results\":[" + Heard + "],\"waiting\":[]}", "$.newLines")]
        [InlineData(Head + Nothing + ",\"try\":1}", "$.try")]
        [InlineData(Head + Nothing + ",\"try\":{\"state\":\"open\"}}", "$.try.attempt")]
        public void A_text_that_is_no_book_is_refused_at_the_path_of_its_fault(string text, string path) => AssertRefusedAt(path, text);

        [Theory]
        [InlineData("state", "$.try.state")]
        [InlineData("attempt", "$.try.attempt")]
        [InlineData("record", "$.try.record")]
        [InlineData("end", "$.try.end")]
        [InlineData("peak", "$.try.peak")]
        public void An_ended_try_without_one_of_its_members_is_refused_there(string missing, string path)
        {
            JObject ended = EndedTry();
            Assert.True(ended.Remove(missing));

            AssertRefusedAt(path, TextOf(BookWith(ended)));
        }

        [Fact]
        public void A_try_with_the_record_of_another_lot_or_mode_or_with_a_state_of_no_try_is_refused()
        {
            JObject otherLot = EndedTry();
            otherLot["attempt"]!["duel"] = "0000000000000000000000000000000b";
            JObject otherMode = EndedTry();
            otherMode["record"] = otherMode.Value<string>("record")!.Replace("competitive", "campaign", StringComparison.OrdinalIgnoreCase);
            JObject otherState = EndedTry();
            otherState["state"] = "counted";

            AssertRefusedAt("$.try.record", TextOf(BookWith(otherLot)));
            AssertRefusedAt("$.try.record", TextOf(BookWith(otherMode)));
            AssertRefusedAt("$.try.state", TextOf(BookWith(otherState)));
        }

        [Fact]
        public void A_try_at_a_text_the_engine_does_not_load_as_a_level_is_refused()
        {
            string refused = BrokenLevelTexts.ByCase.Values.First(broken => broken.Problem is ExpectedProblem.Rejected).Text;
            JObject ended = EndedTry();
            ended["attempt"]!["text"] = refused;

            AssertRefusedAt("$.try.attempt", TextOf(BookWith(ended)));
        }

        private static JObject Attempt() => new()
        {
            ["duel"] = "0000000000000000000000000000000a",
            ["kind"] = "rated",
            ["seat"] = "second",
            ["text"] = Board.Text,
            ["par"] = Board.Par.Bays.Value,
            ["due"] = Due,
        };

        /// <summary>The attempt's lot, as the phone loads it from the server's answer.</summary>
        private static DuelLot Lot()
        {
            string reply = JsonConvert.SerializeObject(new JObject { ["output"] = new JObject { ["state"] = "playing", ["attempt"] = Attempt() } });
            return DuelAnswerJson.ReadStart(reply) is FileLoadResult<DuelStartAnswer>.Loaded { Value: DuelStartAnswer.Playing playing }
                && DuelLot.Of(playing.Attempt).TryGet(out DuelLot? lot)
                ? lot
                : throw new XunitException("The attempt does not read.");
        }

        /// <summary>A try won at par, as the book keeps it.</summary>
        private static JObject EndedTry()
        {
            DuelLot lot = Lot();
            var session = new GameSession(lot.Entry, PlayMode.Competitive, new ManualClock(0), _ => { });
            LotPlays.WinAtPar(session);
            return new JObject
            {
                ["state"] = "ended",
                ["attempt"] = Attempt(),
                ["record"] = RecordJson.Write(lot.RecordOf(session.Kept.Actions), ExitJson.Instance),
                ["end"] = "won",
                ["peak"] = session.Peak.Bays.Value,
            };
        }

        private static JObject BookWith(JObject ownTry) => new()
        {
            ["format"] = "covered-lot-duels",
            ["formatVersion"] = 1,
            ["pageSeen"] = true,
            ["results"] = new JArray(),
            ["waiting"] = new JArray(),
            ["try"] = ownTry,
        };

        private static string TextOf(JObject book) => book.ToString(Formatting.None);

        private static DuelBook Loaded(string text) => DuelBookJson.Read(text) switch
        {
            FileLoadResult<DuelBook>.Loaded loaded => loaded.Value,
            FileLoadResult<DuelBook>.Invalid invalid => throw new XunitException(string.Join("; ", invalid.Problems.Select(problem => problem.Path + " " + problem.Message))),
            _ => throw new XunitException("The book neither reads nor is refused."),
        };

        private static void AssertRefusedAt(string path, string text) =>
            Assert.Contains(path, Assert.IsType<FileLoadResult<DuelBook>.Invalid>(DuelBookJson.Read(text)).Problems.Select(problem => problem.Path));

        /// <summary>The two texts hold the same members with the same values, in any order.</summary>
        private static void AssertSame(string expected, string actual) =>
            Assert.True(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(actual)), "Expected " + expected + "\nActual   " + actual);
    }
}
