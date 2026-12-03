using CoveredLot.Core.Session;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The game's play clock (P12 item 8): the time a steady clock runs while the game is in front, from the clock's
    /// making; it stands still while the game is paused or has no focus, and a steady reading that goes back is no time.
    /// </summary>
    public sealed class FrontPlayClockTests
    {
        private long _steady = 1_000;

        [Fact]
        public void The_clock_runs_from_its_making_while_the_game_is_in_front()
        {
            var clock = new FrontPlayClock(() => _steady);

            long atMaking = clock.Elapsed.Value;
            _steady = 1_750;

            Assert.Equal(new[] { 0L, 750L }, new[] { atMaking, clock.Elapsed.Value });
        }

        [Fact]
        public void It_stands_still_while_paused_or_without_focus_and_runs_on_from_where_it_stood()
        {
            var clock = new FrontPlayClock(() => _steady);

            _steady = 1_100;
            clock.Focused(false);
            _steady = 6_000;
            long withoutFocus = clock.Elapsed.Value;
            clock.Paused(true);
            clock.Focused(true);
            _steady = 9_000;
            long pausedWithFocus = clock.Elapsed.Value;
            clock.Paused(false);
            _steady = 9_250;

            Assert.Equal(new[] { 100L, 100L, 350L }, new[] { withoutFocus, pausedWithFocus, clock.Elapsed.Value });
        }

        [Fact]
        public void Each_run_adds_to_the_play_time()
        {
            var clock = new FrontPlayClock(() => _steady);

            _steady = 1_100;
            clock.Paused(true);
            _steady = 2_000;
            clock.Paused(false);
            _steady = 2_200;
            clock.Focused(false);
            _steady = 3_000;
            clock.Focused(true);
            _steady = 3_300;

            Assert.Equal(600L, clock.Elapsed.Value);
        }

        [Fact]
        public void It_stands_still_while_a_sheet_covers_the_board_and_runs_on_once_it_is_gone()
        {
            var clock = new FrontPlayClock(() => _steady);

            _steady = 1_200;
            clock.BoardCovered(true);
            clock.Focused(false);
            clock.Focused(true);
            clock.Paused(true);
            clock.Paused(false);
            _steady = 30_000;
            long whileCovered = clock.Elapsed.Value;
            clock.Paused(true);
            clock.BoardCovered(false);
            _steady = 40_000;
            long pausedAfterTheSheet = clock.Elapsed.Value;
            clock.Paused(false);
            _steady = 40_300;

            Assert.Equal(new[] { 200L, 200L, 500L }, new[] { whileCovered, pausedAfterTheSheet, clock.Elapsed.Value });
        }

        [Fact]
        public void Being_told_what_it_already_knows_loses_no_time()
        {
            var clock = new FrontPlayClock(() => _steady);

            _steady = 1_400;
            clock.Focused(true);
            clock.Paused(false);
            _steady = 1_500;

            Assert.Equal(500L, clock.Elapsed.Value);
        }

        [Fact]
        public void A_steady_reading_that_goes_back_counts_as_no_time()
        {
            var clock = new FrontPlayClock(() => _steady);

            _steady = 400;
            long backwards = clock.Elapsed.Value;
            clock.Paused(true);
            _steady = 500;
            clock.Paused(false);
            _steady = 700;

            Assert.Equal(new[] { 0L, 200L }, new[] { backwards, clock.Elapsed.Value });
        }
    }
}
