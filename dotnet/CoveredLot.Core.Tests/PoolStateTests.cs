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
    /// What the Daily Lot's pool holds, as the pool tool reads it: the boards and the figures by their days; the days from
    /// today on that still need a board, past days left aside; how many days in a row from today the pool covers; and a
    /// state with a key that is not a day's, a value that does not read or a key given twice does not read, with a message
    /// that names the day and quotes no board.
    /// </summary>
    public sealed class PoolStateTests
    {
        private static readonly DailyDay Today = DailyDayTests.Day("2026-12-17");

        [Fact]
        public void The_state_holds_each_board_and_each_day_s_figures_by_its_day()
        {
            IReadOnlyList<DailyBoard> boards = DailyBoards.Boards(2);

            PoolState state = PoolState.Of(
                new[] { BoardItem(Today, boards[0]), BoardItem(Today.Plus(1), boards[1]) },
                new[] { FiguresItem(Today) });

            Assert.Equal(boards[0].Fingerprint, state.Boards[Today].Fingerprint);
            Assert.Equal(boards[1].Fingerprint, state.Boards[Today.Plus(1)].Fingerprint);
            Assert.Equal(new[] { Today }, state.Figures.Keys);
        }

        [Fact]
        public void The_missing_days_are_those_from_today_on_with_no_board_and_past_days_do_not_count()
        {
            IReadOnlyList<DailyBoard> boards = DailyBoards.Boards(3);
            PoolState state = PoolState.Of(
                new[] { BoardItem(Today.Plus(-1), boards[0]), BoardItem(Today.Plus(1), boards[1]), BoardItem(Today.Plus(3), boards[2]) },
                Array.Empty<CustomItem>());

            Assert.Equal(new[] { Today, Today.Plus(2), Today.Plus(4) }, state.MissingBoards(Today, 5));
            Assert.Equal(new[] { Today }, state.MissingBoards(Today, 1));
            Assert.Equal(0, state.DaysAhead(Today));
            Assert.Equal(1, state.DaysAhead(Today.Plus(1)));
        }

        [Fact]
        public void The_days_ahead_run_from_today_to_the_first_day_with_no_board()
        {
            IReadOnlyList<DailyBoard> boards = DailyBoards.Boards(4);
            PoolState state = PoolState.Of(
                new[] { BoardItem(Today, boards[0]), BoardItem(Today.Plus(1), boards[1]), BoardItem(Today.Plus(3), boards[2]), BoardItem(Today.Plus(-1), boards[3]) },
                Array.Empty<CustomItem>());

            Assert.Equal(2, state.DaysAhead(Today));
            Assert.Equal(new[] { Today.Plus(2) }, state.MissingBoards(Today, 4));
        }

        [Fact]
        public void An_empty_pool_misses_every_day_asked_for()
        {
            PoolState state = PoolState.Of(Array.Empty<CustomItem>(), Array.Empty<CustomItem>());

            Assert.Equal(Enumerable.Range(0, 60).Select(Today.Plus), state.MissingBoards(Today, 60));
            Assert.Equal(0, state.DaysAhead(Today));
        }

        [Fact]
        public void A_key_that_is_not_a_day_s_is_refused_without_quoting_it()
        {
            PoolException refused = Assert.Throws<PoolException>(() => PoolState.Of(
                new[] { new CustomItem("secret-key", DailyBoards.Board(0).ToJson()) }, Array.Empty<CustomItem>()));

            Assert.DoesNotContain("secret-key", refused.Message, StringComparison.Ordinal);
            Assert.Contains(DailyBoard.CustomId, refused.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void A_board_that_does_not_read_is_refused_by_its_day_without_quoting_it()
        {
            var broken = (JObject)DailyBoards.Board(0).ToJson().DeepClone();
            broken["par"] = 99;

            PoolException refused = Assert.Throws<PoolException>(() => PoolState.Of(
                new[] { new CustomItem(Today.Key, broken) }, Array.Empty<CustomItem>()));

            Assert.Contains(Today.Key, refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("=", refused.Message, StringComparison.Ordinal);
            Assert.IsType<FormatException>(refused.InnerException);
        }

        [Fact]
        public void Figures_that_do_not_read_are_refused_by_their_day()
        {
            PoolException refused = Assert.Throws<PoolException>(() => PoolState.Of(
                Array.Empty<CustomItem>(), new[] { new CustomItem(Today.Key, new JObject()) }));

            Assert.Contains(Today.Key, refused.Message, StringComparison.Ordinal);
            Assert.Contains(DailyFigures.CustomId, refused.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void A_day_given_twice_is_refused()
        {
            DailyBoard board = DailyBoards.Board(0);

            Assert.Throws<PoolException>(() => PoolState.Of(new[] { BoardItem(Today, board), BoardItem(Today, board) }, Array.Empty<CustomItem>()));
        }

        private static CustomItem BoardItem(DailyDay day, DailyBoard board) => new(day.Key, board.ToJson());

        private static CustomItem FiguresItem(DailyDay day) => new(day.Key, DailyFigures.Zero.ToJson());
    }
}
