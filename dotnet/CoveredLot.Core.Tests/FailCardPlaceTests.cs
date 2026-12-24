using System.Linq;
using CoveredLot.Core.Layout;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The place of the fail card with its rescues (Q234), on the design's six windows as docs/design-q198/pick/fail.css has it,
    /// with the lot and the bays where the play screen has them there; and on windows and lots between them.
    /// </summary>
    public sealed class FailCardPlaceTests
    {
        [Theory]
        [InlineData(360, 808, FailCardForm.Phone, 16, 328, 684, 10)]
        [InlineData(396, 800, FailCardForm.Split, 16, 364, 623, 10)]
        [InlineData(500, 800, FailCardForm.Tall, 50, 400, 636, 10)]
        [InlineData(772, 800, FailCardForm.Upright, 24, 724, 610, 19)]
        public void Where_the_card_goes_by_its_foot_it_ends_over_the_bays(int width, int height, FailCardForm form, int left, int cardWidth, int foot, int underTheWords)
        {
            foreach (int choices in form == FailCardForm.Upright ? new[] { 3, 4 } : new[] { 2, 3, 4 })
            {
                FailCardPlace place = PlaceOn(width, height, choices);

                Assert.Equal((form, left, cardWidth, underTheWords), (place.Form, place.Left.Value, place.Width.Value, place.UnderTheWords.Value));
                Assert.Equal(foot, Value(place.Foot));
                Assert.False(place.Top.HasValue);
            }
        }

        [Theory]
        [InlineData(829, 800, FailCardForm.Sideways, 28, 772, 306, 16)]
        [InlineData(1280, 800, FailCardForm.Wide, 22, 692, 197, 19)]
        public void Where_the_card_goes_by_its_top_it_begins_as_drawn(int width, int height, FailCardForm form, int left, int cardWidth, int top, int underTheWords)
        {
            foreach (int choices in new[] { 3, 4 })
            {
                FailCardPlace place = PlaceOn(width, height, choices);

                Assert.Equal((form, left, cardWidth, underTheWords), (place.Form, place.Left.Value, place.Width.Value, place.UnderTheWords.Value));
                Assert.Equal(top, Value(place.Top));
                Assert.False(place.Foot.HasValue);
            }
        }

        [Fact]
        public void With_a_single_rescue_an_open_window_has_the_phone_s_card_over_the_lot_and_beside_its_fold()
        {
            FailCardPlace upright = PlaceOn(772, 800, choices: 2);
            FailCardPlace sideways = PlaceOn(829, 800, choices: 2);
            FailCardPlace wide = PlaceOn(1280, 800, choices: 2);

            Assert.All(new[] { upright, sideways, wide }, place => Assert.Equal((FailCardForm.Phone, 328), (place.Form, place.Width.Value)));
            Assert.Equal((30, 610), (upright.Left.Value, Value(upright.Foot)));
            Assert.Equal((108, 328, 16), (sideways.Left.Value, Value(sideways.Top), sideways.UnderTheWords.Value));
            Assert.Equal((204, 219), (wide.Left.Value, Value(wide.Top)));
        }

        /// <summary>The fold's band is 12 units to each side of the screen's middle.</summary>
        [Theory]
        [InlineData(772, 748)]
        [InlineData(772, 927)]
        [InlineData(829, 748)]
        [InlineData(900, 880)]
        public void No_choice_lies_in_a_fold(int width, int height)
        {
            var shape = WindowShape.Of(new PanelSize(Across(width), Down(height)));
            FailCardPlace two = PlaceOn(width, height, choices: 2);
            FailCardPlace more = PlaceOn(width, height, choices: 4);

            if (shape.FoldsDownTheMiddle)
            {
                Assert.True(two.Left.Value + two.Width.Value <= (width / 2) - 12);
                Assert.Equal(width / 2, more.Left.Value + (more.Width.Value / 2));
            }
            else
            {
                Assert.Equal(height / 2, Value(more.Top) + 94);
                Assert.Equal(height / 2, Value(two.Top) + 72);
            }
        }

        [Fact]
        public void On_a_wide_window_the_card_begins_under_the_foot_of_the_row_nearest_to_its_middle_place()
        {
            foreach (int side in new[] { 5, 6, 7, 8 })
            {
                LotGeometry lot = LotIn(Rect(16, 16, 704, 726), side);
                FailCardPlace place = FailCardPlace.For(WindowShape.Of(Screen(1280, 800)), 4, Screen(1280, 800), lot, Rect(757, 624, 507, 124));
                int[] feet = Enumerable.Range(0, side + 1).Select(row => lot.Lot.Y.Value + (row * lot.Cell)).ToArray();
                int middlePlace = lot.Lot.Y.Value + (side * lot.Cell / 2) - 174;

                Assert.Contains(Value(place.Top) - 1, feet);
                Assert.InRange(Value(place.Top) - 1 - middlePlace, -(lot.Cell + 1) / 2, (lot.Cell + 1) / 2);
            }
        }

        [Fact]
        public void On_a_wide_window_whose_lot_is_narrower_than_the_card_it_stays_inside_the_window()
        {
            FailCardPlace place = FailCardPlace.For(WindowShape.Of(Screen(1280, 800)), 4, Screen(1280, 800), LotIn(Rect(0, 16, 300, 726), side: 6), Rect(757, 624, 507, 124));

            Assert.Equal(8, place.Left.Value);
        }

        /// <summary>The lot's and the bays' bands as the play screen lays them out on these windows for a lot of 8 by 8.</summary>
        private static FailCardPlace PlaceOn(int width, int height, int choices)
        {
            WindowShape shape = WindowShape.Of(Screen(width, height));
            (PanelRect lot, PanelRect bays) = shape.Ticket switch
            {
                TicketForm.Phone => (Rect(6, 172, 348, 350), Rect(0, 690, width, 90)),
                TicketForm.Split => (Rect(66, 158, 264, 286), Rect(16, 629, width - 32, 90)),
                TicketForm.Tall => (Rect(94, 159, 312, 334), Rect(16, 642, width - 32, 90)),
                TicketForm.Square => (Rect(16, 80, 512, 534), Rect(16, 639, 512, 90)),
                TicketForm.Wide => (Rect(16, 16, 704, 726), Rect(757, 624, 507, 124)),
                _ => throw new XunitException("no such window"),
            };

            return FailCardPlace.For(shape, choices, Screen(width, height), LotIn(lot, side: 8), bays);
        }

        private static LotGeometry LotIn(PanelRect band, int side) =>
            LotSize.Of(side, side).TryGet(out LotSize size) && LotGeometry.Fit(band, size, LotStage.Play).TryGet(out LotGeometry? lot) ? lot : throw new XunitException("no lot fits");

        private static PanelSize Screen(int width, int height) => new(Across(width), Down(height));

        private static PanelRect Rect(int left, int top, int width, int height) => new(Across(left), Down(top), new PanelSize(Across(width), Down(height)));

        private static int Value(Option<VerticalPanelUnits> edge) => edge.TryGet(out VerticalPanelUnits at) ? at.Value : throw new XunitException("the card does not go by this edge");
    }
}
