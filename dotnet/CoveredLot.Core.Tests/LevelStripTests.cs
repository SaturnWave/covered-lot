using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Layout;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The home's strip of level cells in each layout (Q180, design C's early home), which slides under a finger (Q181): a
    /// row of four on a phone, sliding sideways a cell at a time and opening with the next level last; three rows on a square
    /// window and four on a wide one, sliding up and down a row at a time and opening with the next level's row second, as C
    /// draws Level 7; opening at Level 1 near the pack's start, and at its last level near its end and once every level is
    /// played; each slot holding the level its step and place give it, and none past the pack's last. Under the Daily Lot's
    /// ticket (Q199) the cells are lower, and a square window shows two rows.
    /// </summary>
    public sealed class LevelStripTests
    {
        private const int GreyboxLevels = 91;

        [Theory]
        [InlineData(ScreenLayout.Column, StripSlide.Sideways, 1, 4, 5)]
        [InlineData(ScreenLayout.Square, StripSlide.UpAndDown, 3, 12, 16)]
        [InlineData(ScreenLayout.Wide, StripSlide.UpAndDown, 4, 16, 20)]
        public void The_strip_shows_rows_of_four_and_lays_out_one_more_cell_or_row_to_slide_in(ScreenLayout layout, StripSlide slide, int rows, int cells, int slots)
        {
            LevelStrip strip = LevelStrip.Of(layout);

            Assert.Equal(slide, strip.Slide);
            Assert.Equal(new[] { rows, cells, slots }, new[] { strip.Rows, strip.Cells, strip.Slots });
        }

        [Theory]
        [InlineData(ScreenLayout.Column, StripSlide.Sideways, 1, 4, 5)]
        [InlineData(ScreenLayout.Square, StripSlide.UpAndDown, 2, 8, 12)]
        [InlineData(ScreenLayout.Wide, StripSlide.UpAndDown, 4, 16, 20)]
        public void Under_a_ticket_a_square_window_shows_two_rows_and_every_cell_is_lower(ScreenLayout layout, StripSlide slide, int rows, int cells, int slots)
        {
            LevelStrip strip = LevelStrip.UnderATicket(layout);

            Assert.Equal(slide, strip.Slide);
            Assert.Equal(new[] { rows, cells, slots }, new[] { strip.Rows, strip.Cells, strip.Slots });
            Assert.Equal(new[] { 67, 61 }, new[] { LevelStrip.Of(layout).CellHeight.Value, strip.CellHeight.Value });
        }

        [Fact]
        public void Under_a_ticket_a_square_window_still_opens_with_the_next_level_s_row_second()
        {
            StripLevels strip = LevelStrip.UnderATicket(ScreenLayout.Square).Over(GreyboxLevels);

            Assert.Equal("29 30 31 32 33 34 35 36 37 38 39 40", Levels(strip, strip.StartFor(Option.Some(new LevelNumber(34))), 12));
        }

        /// <summary>The furthest step shows the pack's last level last: by cells sideways, by rows of four up and down.</summary>
        [Theory]
        [InlineData(ScreenLayout.Column, GreyboxLevels, 87)]
        [InlineData(ScreenLayout.Column, 4, 0)]
        [InlineData(ScreenLayout.Column, 3, 0)]
        [InlineData(ScreenLayout.Square, GreyboxLevels, 20)]
        [InlineData(ScreenLayout.Square, 12, 0)]
        [InlineData(ScreenLayout.Square, 13, 1)]
        [InlineData(ScreenLayout.Wide, GreyboxLevels, 19)]
        [InlineData(ScreenLayout.Wide, 1083, 267)]
        [InlineData(ScreenLayout.Wide, 0, 0)]
        public void The_strip_slides_as_far_as_its_last_level(ScreenLayout layout, int levels, int last)
        {
            Assert.Equal(new StripStep(last), LevelStrip.Of(layout).Over(levels).Last);
        }

        /// <summary>A next level of 0 stands for none: every level is played.</summary>
        [Theory]
        [InlineData(ScreenLayout.Column, 1, GreyboxLevels, 1)]
        [InlineData(ScreenLayout.Column, 5, GreyboxLevels, 2)]
        [InlineData(ScreenLayout.Column, 7, GreyboxLevels, 4)]
        [InlineData(ScreenLayout.Column, 91, GreyboxLevels, 88)]
        [InlineData(ScreenLayout.Column, 0, GreyboxLevels, 88)]
        [InlineData(ScreenLayout.Square, 5, GreyboxLevels, 1)]
        [InlineData(ScreenLayout.Square, 7, GreyboxLevels, 1)]
        [InlineData(ScreenLayout.Square, 13, GreyboxLevels, 9)]
        [InlineData(ScreenLayout.Square, 16, GreyboxLevels, 9)]
        [InlineData(ScreenLayout.Square, 17, GreyboxLevels, 13)]
        [InlineData(ScreenLayout.Square, 85, GreyboxLevels, 81)]
        [InlineData(ScreenLayout.Square, 91, GreyboxLevels, 81)]
        [InlineData(ScreenLayout.Square, 0, GreyboxLevels, 81)]
        [InlineData(ScreenLayout.Square, 2, 3, 1)]
        [InlineData(ScreenLayout.Wide, 7, GreyboxLevels, 1)]
        [InlineData(ScreenLayout.Wide, 20, GreyboxLevels, 13)]
        [InlineData(ScreenLayout.Wide, 0, GreyboxLevels, 77)]
        public void The_strip_opens_before_the_next_level_and_stops_at_the_pack_s_last(ScreenLayout layout, int next, int levels, int first)
        {
            Option<LevelNumber> nextLevel = next > 0 ? Option.Some(new LevelNumber(next)) : Option.None<LevelNumber>();
            StripLevels strip = LevelStrip.Of(layout).Over(levels);

            Assert.Equal(Option.Some(new LevelNumber(first)), strip.At(strip.StartFor(nextLevel), 0));
        }

        [Fact]
        public void A_sideways_strip_s_slots_hold_the_levels_from_its_step_on_and_none_past_the_last()
        {
            StripLevels strip = LevelStrip.Of(ScreenLayout.Column).Over(5);

            Assert.Equal("2 3 4 5 -", Levels(strip, new StripStep(1), 5));
        }

        [Fact]
        public void An_up_and_down_strip_s_slots_hold_its_rows_of_four_and_the_row_below_them()
        {
            StripLevels strip = LevelStrip.Of(ScreenLayout.Square).Over(GreyboxLevels);

            Assert.Equal("9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24", Levels(strip, new StripStep(2), 16));
        }

        [Fact]
        public void At_the_last_step_the_slots_past_the_pack_s_last_level_hold_none()
        {
            StripLevels strip = LevelStrip.Of(ScreenLayout.Wide).Over(GreyboxLevels);

            Assert.Equal("77 78 79 80 81 82 83 84 85 86 87 88 89 90 91 - - - - -", Levels(strip, strip.Last, 20));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(16)]
        public void A_slot_the_strip_does_not_have_is_refused(int slot)
        {
            StripLevels strip = LevelStrip.Of(ScreenLayout.Square).Over(GreyboxLevels);

            Assert.Throws<ArgumentOutOfRangeException>(() => strip.At(new StripStep(0), slot));
        }

        [Fact]
        public void A_step_back_from_the_first_level_and_a_pack_of_fewer_than_no_levels_are_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StripStep(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelStrip.Of(ScreenLayout.Column).Over(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelStrip.UnderATicket((ScreenLayout)3));
        }

        private static string Levels(StripLevels strip, StripStep step, int slots)
        {
            var shown = new string[slots];
            for (int slot = 0; slot < slots; slot++)
            {
                shown[slot] = strip.At(step, slot).TryGet(out LevelNumber level) ? level.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "-";
            }

            return string.Join(" ", shown);
        }
    }
}
