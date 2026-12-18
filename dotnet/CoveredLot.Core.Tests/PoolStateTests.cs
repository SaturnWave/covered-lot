using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using CoveredLotCloud.Pool;
using Newtonsoft.Json.Linq;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the Daily Lot's pool and the figures' parts hold, as the pool tool reads them: the boards by their days, and the
    /// figures of each day that holds every part, its parts added up; which parts each day lacks, and which days with a
    /// board lack any; the parts read from the items of the months of the pool's days and of the days asked for, each item
    /// once; the days from today on that still need a board, past days left aside; how many days in a row from today the
    /// pool covers; and a state with a key that is not a day's or not a part of a day of its item's month, a value that does
    /// not read, a day whose parts do not add up, or a key given twice, does not read, with a message that names the day and
    /// quotes neither a key nor a board.
    /// </summary>
    public sealed class PoolStateTests
    {
        private const string ZeroPart = "{\"v\":1,\"opened\":0,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}";

        private static readonly DailyDay Today = DailyDayTests.Day("2026-12-17");

        private static readonly IEnumerable<int> AllParts = Enumerable.Range(0, FiguresPartNumber.Count);

        [Fact]
        public void The_state_holds_each_board_by_its_day_and_adds_up_the_figures_of_each_day_with_every_part()
        {
            IReadOnlyList<DailyBoard> boards = DailyBoards.Boards(2);
            DailyDay tomorrow = Today.Plus(1);

            PoolState state = StateOf(
                new[] { BoardItem(Today, boards[0]), BoardItem(tomorrow, boards[1]) },
                Parts(Today, AllParts,
                        (2, "{\"v\":1,\"opened\":3,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}"),
                        (5, "{\"v\":1,\"opened\":0,\"won\":1,\"failed\":1,\"conceded\":0,\"peaks\":{\"4\":1}}"))
                    .Concat(Parts(tomorrow, AllParts.Where(part => part != 7), (0, "{\"v\":1,\"opened\":0,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}"))));

            DailyFigures figures = state.Figures[Today];
            Assert.Equal(boards[0].Fingerprint, state.Boards[Today].Fingerprint);
            Assert.Equal(boards[1].Fingerprint, state.Boards[tomorrow].Fingerprint);
            Assert.Equal(new[] { Today }, state.Figures.Keys);
            Assert.Equal((3, 1, 1, 0), (figures.Opened, figures.Won, figures.Failed, figures.Conceded));
            Assert.Equal(new[] { tomorrow }, state.BoardDaysMissingParts());
            Assert.Equal(new[] { FiguresPartNumber.Of(7) }, state.MissingParts(tomorrow));
            Assert.Empty(state.MissingParts(Today));
            Assert.Equal(FiguresPartNumber.All, state.MissingParts(Today.Plus(2)));
        }

        [Fact]
        public void The_parts_are_read_from_the_items_of_the_months_of_the_pool_s_days_and_of_the_days_asked_for_each_once()
        {
            var read = new List<string>();
            IReadOnlyList<DailyBoard> boards = DailyBoards.Boards(2);

            _ = PoolState.Of(
                new[] { BoardItem(Today, boards[0]), BoardItem(DailyDayTests.Day("2026-12-31"), boards[1]) },
                customId =>
                {
                    read.Add(customId);
                    return Array.Empty<CustomItem>();
                },
                new[] { DailyDayTests.Day("2026-12-30"), DailyDayTests.Day("2027-01-01"), DailyDayTests.Day("2027-01-02") });

            Assert.Equal(new[] { "test-daily-figures-2026-12", "test-daily-figures-2027-01" }, read);
        }

        [Fact]
        public void The_missing_days_are_those_from_today_on_with_no_board_and_past_days_do_not_count()
        {
            IReadOnlyList<DailyBoard> boards = DailyBoards.Boards(3);
            PoolState state = StateOf(
                new[] { BoardItem(Today.Plus(-1), boards[0]), BoardItem(Today.Plus(1), boards[1]), BoardItem(Today.Plus(3), boards[2]) },
                Enumerable.Empty<(string, CustomItem)>());

            Assert.Equal(new[] { Today, Today.Plus(2), Today.Plus(4) }, state.MissingBoards(Today, 5));
            Assert.Equal(new[] { Today }, state.MissingBoards(Today, 1));
            Assert.Equal(0, state.DaysAhead(Today));
            Assert.Equal(1, state.DaysAhead(Today.Plus(1)));
        }

        [Fact]
        public void The_days_ahead_run_from_today_to_the_first_day_with_no_board()
        {
            IReadOnlyList<DailyBoard> boards = DailyBoards.Boards(4);
            PoolState state = StateOf(
                new[] { BoardItem(Today, boards[0]), BoardItem(Today.Plus(1), boards[1]), BoardItem(Today.Plus(3), boards[2]), BoardItem(Today.Plus(-1), boards[3]) },
                Enumerable.Empty<(string, CustomItem)>());

            Assert.Equal(2, state.DaysAhead(Today));
            Assert.Equal(new[] { Today.Plus(2) }, state.MissingBoards(Today, 4));
        }

        [Fact]
        public void An_empty_pool_misses_every_day_asked_for()
        {
            PoolState state = StateOf(Array.Empty<CustomItem>(), Enumerable.Empty<(string, CustomItem)>(), Today);

            Assert.Equal(Enumerable.Range(0, 60).Select(Today.Plus), state.MissingBoards(Today, 60));
            Assert.Equal(0, state.DaysAhead(Today));
            Assert.Empty(state.BoardDaysMissingParts());
        }

        [Fact]
        public void A_key_that_is_not_a_day_s_is_refused_without_quoting_it()
        {
            PoolException refused = Assert.Throws<PoolException>(() => StateOf(
                new[] { new CustomItem("secret-key", DailyBoards.Board(0).ToJson()) }, Enumerable.Empty<(string, CustomItem)>()));

            Assert.DoesNotContain("secret-key", refused.Message, StringComparison.Ordinal);
            Assert.Contains(DailyBoard.CustomId, refused.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void A_board_that_does_not_read_is_refused_by_its_day_without_quoting_it()
        {
            var broken = (JObject)DailyBoards.Board(0).ToJson().DeepClone();
            broken["par"] = 99;

            PoolException refused = Assert.Throws<PoolException>(() => StateOf(
                new[] { new CustomItem(Today.Key, broken) }, Enumerable.Empty<(string, CustomItem)>()));

            Assert.Contains(Today.Key, refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("=", refused.Message, StringComparison.Ordinal);
            Assert.IsType<FormatException>(refused.InnerException);
        }

        [Fact]
        public void A_day_given_twice_is_refused()
        {
            DailyBoard board = DailyBoards.Board(0);

            Assert.Throws<PoolException>(() => StateOf(new[] { BoardItem(Today, board), BoardItem(Today, board) }, Enumerable.Empty<(string, CustomItem)>()));
        }

        [Theory]
        [InlineData("secret-key")]
        [InlineData("2026-12-17")]
        [InlineData("2026-12-17_8")]
        [InlineData("2027-01-01_0")]
        public void A_key_that_is_not_a_part_of_a_day_of_its_item_s_month_is_refused_without_quoting_it(string key)
        {
            PoolException refused = Assert.Throws<PoolException>(() => StateOf(
                new[] { BoardItem(Today, DailyBoards.Board(0)) },
                new[] { ("test-daily-figures-2026-12", new CustomItem(key, JToken.Parse(ZeroPart))) }));

            Assert.DoesNotContain(key, refused.Message, StringComparison.Ordinal);
            Assert.Contains("test-daily-figures-2026-12", refused.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void A_part_that_does_not_read_is_refused_by_its_day_and_number()
        {
            PoolException refused = Assert.Throws<PoolException>(() => StateOf(
                Array.Empty<CustomItem>(), new[] { ("test-daily-figures-2026-12", new CustomItem("2026-12-17_3", new JObject())) }, Today));

            Assert.Contains("Part 3 of 2026-12-17 in test-daily-figures-2026-12", refused.Message, StringComparison.Ordinal);
            Assert.IsType<FormatException>(refused.InnerException);
        }

        [Fact]
        public void A_day_whose_parts_do_not_add_up_is_refused_by_its_day()
        {
            PoolException refused = Assert.Throws<PoolException>(() => StateOf(
                new[] { BoardItem(Today, DailyBoards.Board(0)) },
                Parts(Today, AllParts, (4, "{\"v\":1,\"opened\":0,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{}}"))));

            Assert.Contains("The parts of the figures of " + Today.Key + " do not add up", refused.Message, StringComparison.Ordinal);
            Assert.IsType<FormatException>(refused.InnerException);
        }

        [Fact]
        public void A_part_given_twice_is_refused()
        {
            Assert.Throws<PoolException>(() => StateOf(new[] { BoardItem(Today, DailyBoards.Board(0)) }, Parts(Today, new[] { 3, 3 })));
        }

        /// <summary>The state of the pool's items and of the parts, each part given with its item's custom id.</summary>
        private static PoolState StateOf(IEnumerable<CustomItem> boards, IEnumerable<(string CustomId, CustomItem Part)> parts, params DailyDay[] asked) =>
            PoolState.Of(
                boards,
                customId => parts.Where(part => part.CustomId == customId).Select(part => part.Part).ToList(),
                asked);

        /// <summary>The day's parts with the given numbers, each with its month's custom id: zero, but those given.</summary>
        private static IEnumerable<(string CustomId, CustomItem Part)> Parts(DailyDay day, IEnumerable<int> numbers, params (int Part, string Stored)[] given) =>
            numbers.Select(number => (
                FiguresParts.CustomIdOf(day),
                new CustomItem(
                    FiguresParts.KeyOf(day, FiguresPartNumber.Of(number)),
                    JToken.Parse(given.Where(entry => entry.Part == number).Select(entry => entry.Stored).SingleOrDefault() ?? ZeroPart))));

        private static CustomItem BoardItem(DailyDay day, DailyBoard board) => new(day.Key, board.ToJson());
    }
}
