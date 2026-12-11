using CoveredLot.Core.Layout;
using Xunit;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The lane of the play screen's toast and cards (Q174), at the designs' windows: the whole width on a phone; on a wider
    /// window the phone column's 360 units, centred over the lot as far as the screen allows; upright on the inner screen,
    /// on the lot's side of the fold's 24-unit band down the middle, where that side has room for the lane.
    /// </summary>
    public sealed class OverlayLaneTests
    {
        [Theory]
        [InlineData(360, 808)]
        [InlineData(300, 640)]
        public void On_a_phone_the_lane_runs_across_the_screen(int width, int height)
        {
            OverlayLane lane = OverlayLane.For(Shape(width, height), Across(width), Band(6, 120, width - 12, 400));

            Assert.Equal("0, 0", Margins(lane));
        }

        /// <summary>A tablet sideways, design B's wide layout: the lot's band from 16 to 676, so the lane centred at 346.</summary>
        [Fact]
        public void On_a_wider_window_the_lane_is_the_phone_column_centred_over_the_lot()
        {
            OverlayLane lane = OverlayLane.For(Shape(1280, 800), Across(1280), Band(16, 16, 660, 768));

            Assert.Equal("166, 754", Margins(lane));
        }

        [Fact]
        public void A_lane_centred_over_a_lot_near_the_screen_s_side_stops_at_that_side()
        {
            Assert.Equal("0, 640", Margins(OverlayLane.For(Shape(1000, 800), Across(1000), Band(0, 16, 200, 600))));
            Assert.Equal("640, 0", Margins(OverlayLane.For(Shape(1000, 800), Across(1000), Band(800, 16, 200, 600))));
        }

        /// <summary>
        /// The inner screen upright, 772 units wide: the fold's band runs from 374 to 398. Design B's lot from 16 to 528 would
        /// centre the lane from 92 to 452, across the band; the lane keeps left of it instead, from 14 to 374.
        /// </summary>
        [Fact]
        public void Upright_on_the_inner_screen_the_lane_keeps_to_the_lot_s_side_of_the_fold()
        {
            OverlayLane left = OverlayLane.For(Shape(772, 800), Across(772), Band(16, 70, 512, 560));
            OverlayLane right = OverlayLane.For(Shape(772, 800), Across(772), Band(300, 70, 400, 560));

            Assert.Equal("14, 398", Margins(left));
            Assert.Equal("398, 14", Margins(right));
        }

        /// <summary>Sideways the fold runs across the screen, not down it, so the lane stays centred over the lot.</summary>
        [Fact]
        public void Sideways_on_the_inner_screen_the_lane_stays_centred_over_the_lot()
        {
            OverlayLane lane = OverlayLane.For(Shape(829, 800), Across(829), Band(16, 70, 512, 560));

            Assert.Equal("92, 377", Margins(lane));
        }

        /// <summary>A square window upright but too narrow for the lane beside the band, 640 units wide: the lane centred over the lot as before.</summary>
        [Fact]
        public void An_upright_square_window_too_narrow_for_the_lane_beside_the_fold_keeps_it_centred()
        {
            OverlayLane lane = OverlayLane.For(Shape(640, 700), Across(640), Band(16, 70, 400, 500));

            Assert.Equal("36, 244", Margins(lane));
        }

        private static WindowShape Shape(int width, int height) => WindowShape.Of(new PanelSize(Across(width), Down(height)));

        private static PanelRect Band(int x, int y, int width, int height) => new(Across(x), Down(y), new PanelSize(Across(width), Down(height)));

        private static string Margins(OverlayLane lane) => lane.Left.Value + ", " + lane.Right.Value;
    }
}
