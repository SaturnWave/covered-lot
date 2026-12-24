using CoveredLot.Core.Layout;
using Xunit;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The place of the card that teaches Insight (Q229), on the design's six windows as docs/design-q198/pick/insight.html has
    /// it, with Insight's plate and the lot where the play screen has them there; and on windows between them.
    /// </summary>
    public sealed class InsightCardPlaceTests
    {
        [Theory]
        [InlineData(360, 808, 16, 617, 16, 579, 328)]
        [InlineData(396, 800, 16, 555, 34, 517, 328)]
        [InlineData(500, 800, 16, 568, 50, 530, 400)]
        [InlineData(772, 800, 585, 651, 46, 560, 680)]
        [InlineData(829, 800, 613, 651, 74, 485, 680)]
        [InlineData(1280, 800, 758, 548, 28, 566, 680)]
        public void On_the_design_s_windows_the_card_stands_where_it_is_drawn(int width, int height, int plateLeft, int plateTop, int left, int foot, int cardWidth) =>
            Assert.Equal((left, foot, cardWidth), PlaceOn(width, height, Rect(plateLeft, plateTop, 54, 50), Rect(16, 28, 704, 704)));

        /// <summary>A square window as high as the inner screen whose plate stands higher: the card ends over it, wherever the fold is.</summary>
        [Theory]
        [InlineData(772, 800, 562)]
        [InlineData(829, 800, 462)]
        public void On_a_square_window_the_card_makes_room_for_a_plate_under_it(int width, int height, int foot)
        {
            (_, int inTheWay, _) = PlaceOn(width, height, Rect(585, foot - 2, 54, 50), Rect(16, 28, 512, 560));

            Assert.Equal(foot - 2 - 38, inTheWay);
        }

        [Fact]
        public void On_a_wide_window_the_card_stays_inside_it_and_off_a_plate_it_would_cover()
        {
            (int leftOfAnEdge, _, _) = PlaceOn(1280, 800, Rect(1000, 548, 54, 50), Rect(0, 28, 300, 704));
            (int rightOfAnEdge, _, _) = PlaceOn(1280, 800, Rect(100, 548, 54, 50), Rect(980, 28, 300, 704));
            (_, int overThePlate, _) = PlaceOn(1280, 800, Rect(400, 548, 54, 50), Rect(16, 28, 704, 704));

            Assert.Equal((12, 588, 510), (leftOfAnEdge, rightOfAnEdge, overThePlate));
        }

        [Fact]
        public void A_square_window_narrower_than_the_card_leaves_a_margin_at_both_its_sides()
        {
            (int left, _, int width) = PlaceOn(640, 700, Rect(500, 600, 54, 50), Rect(16, 28, 400, 500));

            Assert.Equal((12, 616), (left, width));
        }

        private static (int Left, int Foot, int Width) PlaceOn(int width, int height, PanelRect plate, PanelRect lot)
        {
            var screen = new PanelSize(Across(width), Down(height));
            InsightCardPlace place = InsightCardPlace.For(WindowShape.Of(screen), screen, plate, lot);

            return (place.Left.Value, place.Foot.Value, place.Width.Value);
        }

        private static PanelRect Rect(int left, int top, int width, int height) => new(Across(left), Down(top), new PanelSize(Across(width), Down(height)));
    }
}
