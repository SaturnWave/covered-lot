using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's Daily Lot as the phone keeps it (DailyBookJson), format 1. Each kind of try the desk keeps is written and
    /// read back to the same text; the text's members are the ones the class names; and a text with anything else in it is no
    /// book, at the path of its fault. The books come from the desk's own play, so that the tests hold no lot's text.
    /// </summary>
    public sealed class DailyBookJsonTests
    {
        private const string TodayKey = "2026-12-17";
        private const string TomorrowKey = "2026-12-18";

        private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

        public static TheoryData<string> KeptBooks => new(Books.Keys.Order(StringComparer.Ordinal));

        /// <summary>A book of each state the desk keeps, as its text, by what is in it.</summary>
        private static readonly IReadOnlyDictionary<string, Func<string>> Books = new Dictionary<string, Func<string>>(StringComparer.Ordinal)
        {
            ["empty"] = () => DailyBookJson.Write(DailyBook.Empty),
            ["open"] = () => KeptAfter((_, _, desk) =>
            {
                GameSession session = Begun(desk);
                LotPlays.PlayTheFirst(2, session);
                desk.Leave();
            }),
            ["ended"] = () => KeptAfter((server, _, desk) =>
            {
                server.IsOffline = true;
                LotPlays.WinAtPar(Begun(desk));
            }),
            ["counted"] = () => KeptAfter((_, _, desk) => LotPlays.WinAtPar(Begun(desk))),
            ["refused"] = () => KeptAfter((server, _, desk) =>
            {
                server.IsOffline = true;
                LotPlays.Lose(Begun(desk));
                server.IsOffline = false;
                server.Now = Noon.AddDays(2);
                desk.SendWaiting();
            }),
            ["deleted"] = () => KeptAfter((_, _, desk) =>
            {
                LotPlays.WinAtPar(Begun(desk));
                desk.OnlineDataDeleted();
            }),
            ["unsent"] = () => KeptAfter((server, phone, desk) =>
            {
                server.IsOffline = true;
                LotPlays.WinAtPar(Begun(desk));
                server.IsOffline = false;
                server.Now = Noon.AddDays(1);
                phone.Now = Noon.AddDays(1);
                desk.AskForToday(_ => { });
            }),
            ["solved later"] = () => KeptAfter((_, _, desk) =>
            {
                LotPlays.WinWith(StarRating.One, Begun(desk));
                LotPlays.WinWith(StarRating.Two, Begun(desk));
            }),
            ["streak off"] = () => KeptAfter((_, _, desk) =>
            {
                LotPlays.WinAtPar(Begun(desk));
                desk.SwitchStreak(StreakSwitch.Off);
            }),
        };

        [Theory]
        [MemberData(nameof(KeptBooks))]
        public void A_kept_book_reads_back_to_the_same_text(string book)
        {
            string text = Books[book]();

            DailyBook read = Loaded(text);

            Assert.Equal(text, DailyBookJson.Write(read));
        }

        [Fact]
        public void A_new_player_s_book_holds_only_its_format_and_that_the_page_is_not_seen()
        {
            Assert.Equal("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":false}", Books["empty"]());
        }

        [Theory]
        [InlineData("open", "day,par,pencil,record,state,text")]
        [InlineData("ended", "day,end,par,peak,record,state,text")]
        [InlineData("counted", "day,end,figures,par,peak,state,text")]
        [InlineData("refused", "day,end,par,peak,state,text")]
        [InlineData("deleted", "day,end,par,peak,state,text")]
        public void The_newest_try_holds_the_members_of_its_state(string state, string members)
        {
            JObject newest = Member(Books[state](), "newest");

            Assert.Equal(state, (string?)newest["state"]);
            Assert.Equal(TodayKey, (string?)newest["day"]);
            Assert.Equal(members, string.Join(",", newest.Properties().Select(property => property.Name).Order(StringComparer.Ordinal)));
        }

        [Fact]
        public void A_later_try_with_more_stars_is_kept_by_its_most_bays_beside_the_first()
        {
            string text = Books["solved later"]();
            int par = (int)(Member(text, "newest")["par"] ?? throw new XunitException("no par"));

            DailyBook book = Loaded(text);

            Assert.Equal(par + 1, (int?)JObject.Parse(text)["laterPeak"]);
            Assert.True(book.BestLater.TryGet(out DailyResult? later));
            Assert.Equal((DailyEnd.Won, par + 1, par), (later.End, later.Peak.Bays.Value, later.Par.Bays.Value));
            Assert.All(new[] { "empty", "open", "ended", "counted", "unsent" }, first => Assert.DoesNotContain("laterPeak", Books[first](), StringComparison.Ordinal));
        }

        [Fact]
        public void Only_a_streak_turned_off_is_marked_in_the_book()
        {
            string off = Books["streak off"]();
            string onAgain = KeptAfter((_, _, desk) =>
            {
                LotPlays.WinAtPar(Begun(desk));
                desk.SwitchStreak(StreakSwitch.Off);
                desk.SwitchStreak(StreakSwitch.On);
            });

            Assert.Contains("\"streakOff\":true", off, StringComparison.Ordinal);
            Assert.Equal(StreakSwitch.Off, Loaded(off).Streak);
            Assert.Equal(Books["counted"](), onAgain);
            Assert.DoesNotContain("streakOff", onAgain, StringComparison.Ordinal);
            Assert.Equal(StreakSwitch.On, Loaded(onAgain).Streak);
        }

        [Fact]
        public void An_earlier_day_s_record_waits_beside_the_newest_lot()
        {
            string text = Books["unsent"]();

            Assert.Equal(("ended", TodayKey), ((string?)Member(text, "unsent")["state"], (string?)Member(text, "unsent")["day"]));
            Assert.Equal(("open", TomorrowKey), ((string?)Member(text, "newest")["state"], (string?)Member(text, "newest")["day"]));
            Assert.Equal((TodayKey, "5"), ((string?)Member(text, "days")["first"], (string?)Member(text, "days")["marks"]));
        }

        [Fact]
        public void The_pencil_marks_of_each_vehicle_are_kept_as_one_number()
        {
            PieceId piece = default;
            ColourId colour = default;
            string text = KeptAfter((_, _, desk) =>
            {
                GameSession session = Begun(desk);
                piece = session.Entry.Level.Vehicles.First(vehicle => session.IsShownCovered(vehicle.Id)).Id;
                colour = session.Entry.Level.Vehicles[0].Colour;
                Assert.True(session.ToggleMark(piece, colour));
                desk.Leave();
            });

            var marks = (JArray)(Member(text, "newest")["pencil"] ?? throw new XunitException("no pencil"));

            Assert.Equal(Enumerable.Range(0, marks.Count).Select(vehicle => vehicle == piece.Value ? 1 << colour.Value : 0), marks.Select(mark => (int)mark));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"formatVersion\":1,\"pageSeen\":true}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-save\",\"formatVersion\":1,\"pageSeen\":true}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":2,\"pageSeen\":true}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1}", "$.pageSeen")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":1}", "$.pageSeen")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true,\"more\":1}", "$.more")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true,\"streakOff\":false}", "$.streakOff")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true,\"streakOff\":1}", "$.streakOff")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true,\"days\":{\"marks\":\"5\"}}", "$.days.first")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true,\"days\":{\"first\":\"2026-12-17\",\"marks\":\"50\"}}", "$.days.marks")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true,\"days\":{\"first\":\"2026-12-32\",\"marks\":\"5\"}}", "$.days.marks")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true,\"days\":{\"first\":\"2026-12-17\",\"marks\":\"5\",\"more\":1}}", "$.days.more")]
        [InlineData("{\"format\":\"covered-lot-daily\",\"formatVersion\":1,\"pageSeen\":true,\"newest\":1}", "$.newest")]
        public void A_text_that_is_no_book_is_refused_at_the_path_of_its_fault(string text, string path)
        {
            Assert.Equal(new[] { path }, FaultsIn(text));
        }

        [Theory]
        [InlineData("open", "text", "\"no lot\"", "$.newest.text")]
        [InlineData("open", "record", "\"no record\"", "$.newest.record")]
        [InlineData("open", "pencil", "[]", "$.newest.pencil")]
        [InlineData("open", "more", "1", "$.newest.more")]
        [InlineData("ended", "end", "\"lost\"", "$.newest.end")]
        [InlineData("ended", "peak", "0", "$.newest.peak")]
        [InlineData("counted", "figures", "1", "$.newest.figures")]
        [InlineData("refused", "record", "\"one\"", "$.newest.record")]
        public void A_try_with_another_value_is_refused_at_the_path_of_its_fault(string book, string member, string value, string path)
        {
            JObject root = JObject.Parse(Books[book]());
            ((JObject)(root["newest"] ?? throw new XunitException("no try")))[member] = JToken.Parse(value);

            Assert.Equal(new[] { path }, FaultsIn(root.ToString()));
        }

        [Fact]
        public void A_try_in_no_known_state_is_refused_at_its_state_first()
        {
            JObject root = JObject.Parse(Books["open"]());
            ((JObject)(root["newest"] ?? throw new XunitException("no try")))["state"] = "lost";

            Assert.Equal("$.newest.state", FaultsIn(root.ToString()).First());
        }

        [Theory]
        [InlineData("open", "state")]
        [InlineData("open", "day")]
        [InlineData("open", "record")]
        [InlineData("open", "pencil")]
        [InlineData("ended", "record")]
        [InlineData("ended", "end")]
        [InlineData("ended", "peak")]
        [InlineData("counted", "figures")]
        [InlineData("refused", "peak")]
        public void A_try_without_one_of_its_members_is_refused_at_it(string book, string member)
        {
            JObject root = JObject.Parse(Books[book]());
            Assert.True(((JObject)(root["newest"] ?? throw new XunitException("no try"))).Remove(member));

            Assert.Equal(new[] { "$.newest." + member }, FaultsIn(root.ToString()));
        }

        [Theory]
        [InlineData("\"mode\":\"DailyProof\"", "\"mode\":\"Campaign\"")]
        [InlineData("\"levelId\":\"", "\"levelId\":\"x")]
        public void A_record_that_is_not_of_a_first_try_at_the_lot_is_refused(string theirs, string another)
        {
            JObject root = JObject.Parse(Books["ended"]());
            var newest = (JObject)(root["newest"] ?? throw new XunitException("no try"));
            string record = (string?)newest["record"] ?? throw new XunitException("no record");
            Assert.Contains(theirs, record, StringComparison.Ordinal);
            newest["record"] = record.Replace(theirs, another, StringComparison.Ordinal);

            Assert.Equal(new[] { "$.newest.record" }, FaultsIn(root.ToString()));
        }

        /// <summary>The first try of the book won with one star, so a later one is a win with two or three: with par's bays in use, or one more.</summary>
        [Theory]
        [InlineData(-1)]
        [InlineData(2)]
        [InlineData(1_000_000)]
        public void A_later_try_that_is_no_win_with_more_stars_than_the_first_is_refused(int baysOverPar)
        {
            JObject root = JObject.Parse(Books["solved later"]());
            root["laterPeak"] = (int)(Member(root.ToString(), "newest")["par"] ?? throw new XunitException("no par")) + baysOverPar;

            Assert.Equal(new[] { "$.laterPeak" }, FaultsIn(root.ToString()));
        }

        [Fact]
        public void Beside_a_first_try_that_failed_a_later_win_has_from_par_s_to_all_of_the_lot_s_bays_in_use()
        {
            JObject root = JObject.Parse(Books["refused"]());
            Assert.True(Loaded(root.ToString()).Newest.TryGet(out DailyTry? first));
            int bays = first.Lot.Entry.Level.Bays.Value;

            IEnumerable<int> read = Enumerable.Range(0, bays + 3).Where(peak =>
            {
                root["laterPeak"] = peak;
                return DailyBookJson.Read(root.ToString()) is FileLoadResult<DailyBook>.Loaded;
            });

            int par = first.Lot.Board.Par.Bays.Value;
            Assert.Equal(Enumerable.Range(par, bays - par + 1), read);
        }

        [Theory]
        [InlineData("empty")]
        [InlineData("open")]
        public void A_later_try_without_a_first_that_has_ended_is_refused(string book)
        {
            JObject root = JObject.Parse(Books[book]());
            root["laterPeak"] = 4;

            Assert.Equal(new[] { "$.laterPeak" }, FaultsIn(root.ToString()));
        }

        [Theory]
        [InlineData("\"4\"")]
        [InlineData("true")]
        [InlineData("-4")]
        public void A_later_try_s_most_bays_are_a_number(string value)
        {
            JObject root = JObject.Parse(Books["solved later"]());
            root["laterPeak"] = JToken.Parse(value);

            Assert.Equal(new[] { "$.laterPeak" }, FaultsIn(root.ToString()));
        }

        [Fact]
        public void Only_a_try_whose_record_waits_is_kept_as_unsent()
        {
            JObject root = JObject.Parse(Books["unsent"]());
            root["unsent"] = root["newest"];

            Assert.Equal(new[] { "$.unsent" }, FaultsIn(root.ToString()));
        }

        private static IEnumerable<string> FaultsIn(string text) =>
            DailyBookJson.Read(text) is FileLoadResult<DailyBook>.Invalid invalid
                ? invalid.Problems.Select(problem => problem.Path)
                : throw new XunitException("The text reads as a book.");

        private static DailyBook Loaded(string text) => DailyBookJson.Read(text) switch
        {
            FileLoadResult<DailyBook>.Loaded loaded => loaded.Value,
            FileLoadResult<DailyBook>.Invalid invalid => throw new XunitException("The book does not read: " + string.Join("; ", invalid.Problems.Select(problem => problem.Path + " " + problem.Message))),
            var other => throw new XunitException("The book reads as " + other.GetType().Name + "."),
        };

        private static JObject Member(string text, string name) =>
            (JObject)(JObject.Parse(text)[name] ?? throw new XunitException("The book has no " + name + "."));

        /// <summary>The book the desk keeps after the play, which begins with the day's lot fetched.</summary>
        private static string KeptAfter(Action<ModuleDailyServer, Phone, DailyDesk> play)
        {
            var server = new ModuleDailyServer(Noon);
            server.Pool(TodayKey, PoolBoards.WithACover());
            server.Pool(TomorrowKey, PoolBoards.Board(0));
            var books = new MemoryDailyBooks();
            var phone = new Phone { Now = Noon };
            var desk = new DailyDesk(books, server, () => new UtcInstant(phone.Now.ToUnixTimeSeconds()), new ManualClock(0));
            desk.AskForToday(_ => { });
            play(server, phone, desk);
            return books.Kept.TryGet(out string? text) ? text : throw new XunitException("No book is kept.");
        }

        private static GameSession Begun(DailyDesk desk) =>
            desk.Begin(desk.Today).TryGet(out DailyPlay? play) ? play.Session : throw new XunitException("The desk has no lot of the day.");

        private sealed class Phone
        {
            public DateTimeOffset Now { get; set; }
        }
    }
}
