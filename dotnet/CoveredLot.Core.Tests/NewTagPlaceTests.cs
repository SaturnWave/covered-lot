using CoveredLot.Core.Layout;
using PuzzleCore;
using Xunit;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The place of the card for a new kind of tag (Q234), on the design's six windows as docs/design-q198/pick/tag.css has it,
    /// with the row of tags and the lot where the play screen has them there; and on windows between them.
    /// </summary>
    public sealed class NewTagPlaceTests
    {
        private static readonly PanelRect Lot = Rect(16, 28, 704, 704);

        [Theory]
        [InlineData(360, 808, 51, 0, 16, 328, 55)]
        [InlineData(396, 800, 24, 52, 34, 328, 34)]
        [InlineData(500, 800, 0, 40, 50, 400, 28)]
        [InlineData(772, 800, 0, 52, 46, 680, 330)]
        [InlineData(829, 800, 0, 52, 74, 680, 340)]
        [InlineData(1280, 800, 0, 40, 28, 680, 170)]
        public void On_the_design_s_windows_the_card_stands_where_it_is_drawn(int width, int height, int above, int below, int left, int cardWidth, int top) =>
            Assert.Equal((left, cardWidth, top), PlaceOn(width, height, above, below, row: 272));

        [Fact]
        public void On_a_square_window_the_card_goes_down_with_the_row_over_it_as_far_as_the_window_has_room()
        {
            Assert.Equal(300 + 31 + 27, PlaceOn(772, 927, 28, 56, row: 300).Top);
            Assert.Equal(300 + 47 + 27, PlaceOn(772, 927, 28, 56, row: 300, rowHeight: 47).Top);
            Assert.Equal(800 - 52 - 4 - 401, PlaceOn(772, 800, 0, 52, row: 500).Top);

            NewTagPlace withoutARow = NewTagPlace.For(WindowShape.Of(Screen(772, 800)), Screen(772, 800), Insets(772, 800, 0, 52), Option.None<PanelRect>(), Lot);
            Assert.Equal(Lot.Y, withoutARow.Top);
        }

        [Fact]
        public void On_a_window_without_room_for_it_all_the_card_begins_under_the_bar_at_the_top()
        {
            Assert.Equal(36, PlaceOn(500, 760, 36, 64, row: 272).Top);
        }

        [Fact]
        public void The_card_stays_inside_a_window_narrower_than_it_and_one_whose_lot_lies_at_an_edge()
        {
            NewTagPlace atTheEdge = NewTagPlace.For(WindowShape.Of(Screen(1280, 800)), Screen(1280, 800), Insets(1280, 800, 0, 0), Option.Some(Rect(900, 272, 300, 100)), Rect(980, 28, 300, 704));

            Assert.Equal((12, 616), (PlaceOn(640, 700, 0, 0, row: 200).Left, PlaceOn(640, 700, 0, 0, row: 200).Width));
            Assert.Equal(1280 - 680 - 12, atTheEdge.Left.Value);
        }

        private static (int Left, int Width, int Top) PlaceOn(int width, int height, int above, int below, int row, int rowHeight = 31)
        {
            NewTagPlace place = NewTagPlace.For(WindowShape.Of(Screen(width, height)), Screen(width, height), Insets(width, height, above, below), Option.Some(Rect(546, row, 210, rowHeight)), Lot);

            return (place.Left.Value, place.Width.Value, place.Top.Value);
        }

        private static PanelSize Screen(int width, int height) => new(Across(width), Down(height));

        /// <summary>The insets of a screen of a pixel a unit whose bars take these heights.</summary>
        private static SafeInsets Insets(int width, int height, int above, int below) => SafeInsets.ToPanel(
            new PixelSize(new HorizontalPixels(width), new VerticalPixels(height)),
            new PixelRect(new HorizontalPixels(0), new VerticalPixels(below), new PixelSize(new HorizontalPixels(width), new VerticalPixels(height - above - below))),
            Screen(width, height));

        private static PanelRect Rect(int left, int top, int width, int height) => new(Across(left), Down(top), new PanelSize(Across(width), Down(height)));
    }
}
