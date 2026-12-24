using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLotCloud;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Books of the Daily Lot as a phone may have kept them (DailyBookJson's text), and the owner's home and the day's page
    /// over one, for the tests of what those screens show. The books' lot is a level the game ships; their try is at the lot
    /// of 2026-12-17, a Thursday, which is also the day the screens are shown on.
    /// </summary>
    internal static class KeptDailyBooks
    {
        public const string Today = "2026-12-17";

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>The lot of the books' try.</summary>
        public static PoolBoard Board { get; } = PoolBoards.WithACover();

        public static int Par => Board.Par.Bays.Value;

        /// <summary>The bays of the lot, the most a win can have in use.</summary>
        public static int Bays { get; } = ShippedCatalogue.Listed().Single(listed => ShippedLevels.Text(listed.Presentation.Level.Value) == Board.Text).Entry.Level.Bays.Value;

        /// <summary>A book with the days' marks from the first day on, and no try; none of the days without marks.</summary>
        public static JObject Days(string first, string marks) => Book(new JObject { ["first"] = first, ["marks"] = marks }, newest: null);

        /// <summary>A book whose newest try, today's, the server has counted, with everyone's figures.</summary>
        public static JObject Counted(string firstDay, string marks, DailyResult result, JObject figures) =>
            Book(new JObject { ["first"] = firstDay, ["marks"] = marks }, Try("counted", result, ("figures", figures)));

        /// <summary>The book once a later try at today's lot has solved it with so many bays in use at most.</summary>
        public static JObject SolvedLater(JObject book, int bays)
        {
            book["laterPeak"] = bays;
            return book;
        }

        /// <summary>A book whose newest try, today's, the server refused.</summary>
        public static JObject Refused(string firstDay, string marks, DailyResult result) =>
            Book(new JObject { ["first"] = firstDay, ["marks"] = marks }, Try("refused", result));

        /// <summary>Everyone's figures: the wins at each number of bays from par on, the fails and the concedes.</summary>
        public static JObject Figures(int failed, int conceded, params int[] winsFromParOn)
        {
            var peaks = new JObject();
            for (int index = 0; index < winsFromParOn.Length; index++)
            {
                if (winsFromParOn[index] > 0)
                {
                    peaks[(Par + index).ToString(CultureInfo.InvariantCulture)] = winsFromParOn[index];
                }
            }

            int won = winsFromParOn.Sum();
            return new JObject { ["opened"] = won + failed + conceded, ["won"] = won, ["failed"] = failed, ["conceded"] = conceded, ["peaks"] = peaks };
        }

        /// <summary>The desk of a player who has not seen the Daily Lot yet, on a phone that never reaches the server.</summary>
        public static DailyDesk DeskOfAPlayerNewToIt()
        {
            DateTimeOffset noon = NoonOf(Today);
            return new DailyDesk(new MemoryDailyBooks(), new ModuleDailyServer(noon) { IsOffline = true }, () => new UtcInstant(noon.ToUnixTimeSeconds()), new ManualClock(0));
        }

        /// <summary>The player's result at the books' lot.</summary>
        public static DailyResult Result(DailyEnd end, int bays) => new(end, new Peak(new CapacityCount(bays)), Board.Par);

        /// <summary>The owner's navigator of a game just started over the book, on the day at noon, with a server that answers nothing.</summary>
        public static Navigator Started(JObject? book, string day = Today)
        {
            var books = new MemoryDailyBooks { Kept = book is null ? Option.None<string>() : Option.Some(book.ToString()) };
            DateTimeOffset noon = NoonOf(day);
            return StartedOver(books, new ModuleDailyServer(noon) { IsOffline = true }, noon);
        }

        /// <summary>The owner's navigator of a game just started over the books, with the server, on a phone whose clock reads this time.</summary>
        public static Navigator StartedOver(IDailyBooks books, IDailyServer server, DateTimeOffset now)
        {
            var desk = new DailyDesk(books, server, () => new UtcInstant(now.ToUnixTimeSeconds()), new ManualClock(0));
            return new Navigator(
                new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three)),
                new RecordingCatalogues().Load,
                TestOwner,
                new ManualClock(0),
                new RecordingAttemptLog(),
                new RecordingOfferBook(),
                new LaterAnalyst(),
                Desks.None.With(desk));
        }

        /// <summary>The ticket on the owner's home over the book.</summary>
        public static DailyPage Ticket(JObject? book, string day = Today) =>
            Assert.IsType<AppScreen.Home>(Started(book, day).Screen).DailyTicket.TryGet(out DailyPage? ticket) ? ticket : throw new XunitException("Home has no ticket.");

        /// <summary>The day's page over the book.</summary>
        public static AppScreen.Daily Page(JObject? book, string day = Today)
        {
            Navigator navigator = Started(book, day);
            navigator.ShowDaily();
            return Assert.IsType<AppScreen.Daily>(navigator.Screen);
        }

        private static DateTimeOffset NoonOf(string day) =>
            new DateTimeOffset(DateTime.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture), TimeSpan.Zero).AddHours(12);

        private static JObject Try(string state, DailyResult result, params (string Name, JToken Value)[] more)
        {
            var attempt = new JObject
            {
                ["state"] = state,
                ["day"] = Today,
                ["text"] = Board.Text,
                ["par"] = Par,
                ["end"] = DailyAnswerJson.NameOf(result.End),
                ["peak"] = result.Peak.Bays.Value,
            };
            foreach ((string name, JToken value) in more)
            {
                attempt[name] = value;
            }

            return attempt;
        }

        private static JObject Book(JObject days, JObject? newest)
        {
            var book = new JObject { ["format"] = "covered-lot-daily", ["formatVersion"] = 1, ["pageSeen"] = true, ["days"] = days };
            if (newest is not null)
            {
                book["newest"] = newest;
            }

            return book;
        }
    }
}
