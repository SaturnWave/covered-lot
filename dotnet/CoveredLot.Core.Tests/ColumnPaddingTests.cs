using CoveredLot.Core.Layout;
using Xunit;
using static CoveredLot.Core.Tests.Support.LayoutDescriptions;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The home and play screens' padding in each layout (Q174, Q180), from the Q173 designs' stylesheets
    /// (docs/design-q173/A, B and C), with the safe areas the designs were drawn with (docs/design-q173/README.md): the cover screen's 51 units at the
    /// top, the split screen's estimated 24 at the top and 52 at the foot, and the inner screen's 52 at the foot. The insets
    /// are made on a screen of one pixel a unit, so each is the pixels outside the safe area on its side.
    /// </summary>
    public sealed class ColumnPaddingTests
    {
        [Fact]
        public void Design_As_play_screen_on_the_cover_screen_sits_under_the_top_inset_and_22_units_over_the_foot()
        {
            ColumnPadding padding = ColumnPadding.ForPlay(ScreenLayout.Column, InsetsOf(360, 808, top: 51));

            Assert.Equal("top 51, left 0, bottom 22, right 0", Padding(padding));
        }

        [Fact]
        public void Design_As_play_screen_keeps_30_units_at_the_top_for_the_status_bar_and_adds_22_to_the_bottom_inset()
        {
            ColumnPadding padding = ColumnPadding.ForPlay(ScreenLayout.Column, InsetsOf(396, 800, top: 24, bottom: 52));

            Assert.Equal("top 30, left 0, bottom 74, right 0", Padding(padding));
        }

        [Fact]
        public void Design_As_play_screen_has_the_side_insets_alone_at_its_sides()
        {
            ColumnPadding padding = ColumnPadding.ForPlay(ScreenLayout.Column, InsetsOf(360, 808, top: 51, left: 10, right: 6));

            Assert.Equal("top 51, left 10, bottom 22, right 6", Padding(padding));
        }

        [Fact]
        public void Design_As_home_stands_4_units_under_the_top_inset_16_in_from_the_sides_and_22_over_the_foot()
        {
            ColumnPadding padding = ColumnPadding.ForHome(ScreenLayout.Column, InsetsOf(360, 808, top: 51, left: 10, right: 6));

            Assert.Equal("top 55, left 26, bottom 22, right 22", Padding(padding));
        }

        [Fact]
        public void Design_Bs_play_screen_on_a_square_window_keeps_12_units_over_the_ends_and_16_over_the_sides()
        {
            ColumnPadding padding = ColumnPadding.ForPlay(ScreenLayout.Square, InsetsOf(772, 800, bottom: 52));

            Assert.Equal("top 12, left 16, bottom 64, right 16", Padding(padding));
        }

        [Fact]
        public void Design_Bs_play_screen_on_a_wide_window_keeps_16_units_over_every_inset()
        {
            ColumnPadding padding = ColumnPadding.ForPlay(ScreenLayout.Wide, InsetsOf(1280, 800, bottom: 40, left: 5));

            Assert.Equal("top 16, left 21, bottom 56, right 16", Padding(padding));
        }

        [Fact]
        public void Design_Cs_home_on_a_square_window_stands_10_units_under_the_top_inset_16_over_the_foot_and_16_in_from_the_sides()
        {
            ColumnPadding padding = ColumnPadding.ForHome(ScreenLayout.Square, InsetsOf(829, 800, top: 3, bottom: 52, left: 4, right: 7));

            Assert.Equal("top 13, left 20, bottom 68, right 23", Padding(padding));
        }

        [Fact]
        public void Design_Cs_home_on_a_wide_window_stands_22_units_in_from_the_sides()
        {
            ColumnPadding padding = ColumnPadding.ForHome(ScreenLayout.Wide, InsetsOf(1280, 800, top: 3, bottom: 40, left: 4, right: 7));

            Assert.Equal("top 13, left 26, bottom 56, right 29", Padding(padding));
        }

        [Fact]
        public void A_screen_drawn_as_tickets_stands_4_units_under_the_top_inset_and_16_in_from_the_other_sides()
        {
            ColumnPadding padding = ColumnPadding.ForTicket(InsetsOf(360, 808, top: 51, bottom: 24, left: 10, right: 6));

            Assert.Equal("top 55, left 26, bottom 40, right 22", Padding(padding));
        }

        /// <summary>The page of a duel's replay, as docs/design-q198/pick/replay.css pads its screen in the six windows of the design's pictures.</summary>
        [Theory]
        [InlineData(360, 808, 51, 0, "top 51, left 8, bottom 22, right 8")]
        [InlineData(396, 800, 24, 52, "top 30, left 8, bottom 74, right 8")]
        [InlineData(500, 800, 0, 40, "top 10, left 16, bottom 62, right 16")]
        [InlineData(772, 800, 0, 52, "top 10, left 10, bottom 62, right 10")]
        [InlineData(829, 800, 0, 52, "top 10, left 16, bottom 62, right 16")]
        [InlineData(1280, 800, 0, 40, "top 10, left 22, bottom 56, right 22")]
        public void A_replay_keeps_the_play_screens_room_for_the_status_bar_on_a_phone_and_10_under_the_top_elsewhere(
            int width, int height, int top, int bottom, string expected)
        {
            WindowShape window = WindowShape.Of(new PanelSize(Across(width), Down(height)));

            ColumnPadding padding = ColumnPadding.ForReplay(window, InsetsOf(width, height, top, bottom));

            Assert.Equal(expected, Padding(padding));
        }

        [Fact]
        public void A_replay_adds_the_side_insets_to_its_own()
        {
            ColumnPadding padding = ColumnPadding.ForReplay(WindowShape.PhoneUpright, InsetsOf(360, 808, top: 51, left: 10, right: 6));

            Assert.Equal("top 51, left 18, bottom 22, right 14", Padding(padding));
        }

        /// <summary>The insets of a screen of one pixel a unit whose safe area leaves this many pixels outside it on each side.</summary>
        private static SafeInsets InsetsOf(int width, int height, int top = 0, int bottom = 0, int left = 0, int right = 0)
        {
            var screen = new PixelSize(PixelsAcross(width), PixelsUp(height));
            var safeArea = new PixelRect(
                PixelsAcross(left),
                PixelsUp(bottom),
                new PixelSize(PixelsAcross(width - left - right), PixelsUp(height - top - bottom)));
            return SafeInsets.ToPanel(screen, safeArea, new PanelSize(Across(width), Down(height)));
        }
    }
}
