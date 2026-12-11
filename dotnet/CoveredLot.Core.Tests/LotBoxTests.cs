using CoveredLot.Core.Layout;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.LayoutDescriptions;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A lot's slot fitted as a box, as design B fits it beside its panel on square and wide windows (Q174), with the rooms
    /// the design's pages leave for Level 76's 8x8 lot (docs/design-q173/B/notes.md): 524 x 537 on the inner screen
    /// upright and 581 x 537 sideways, both a cell of 62, and 866 x 728 on a tablet sideways, a cell of 86. The slot is the
    /// lot with its pads and the face's room, so the stage fits the same cell back into it.
    /// </summary>
    public sealed class LotBoxTests
    {
        [Theory]
        [InlineData(524, 537, "512x534")]
        [InlineData(581, 537, "512x534")]
        [InlineData(866, 728, "704x726")]
        public void Level_76s_lot_in_design_Bs_rooms_takes_the_cells_the_design_drew(int width, int height, string slot)
        {
            PanelSize box = LotGeometry.BoxFor(new PanelSize(Across(width), Down(height)), Lot(8, 8), LotStage.Play);

            Assert.Equal(slot, Size(box));
        }

        [Fact]
        public void The_stage_fits_the_boxs_own_cell_back_into_its_slot()
        {
            PanelSize box = LotGeometry.BoxFor(new PanelSize(Across(524), Down(537)), Lot(8, 8), LotStage.Play);

            Option<LotGeometry> fitted = LotGeometry.Fit(new PanelRect(Across(0), Down(0), box), Lot(8, 8), LotStage.Play);

            Assert.True(fitted.TryGet(out LotGeometry? geometry), "The box's slot has no room for its lot.");
            Assert.Equal(62, geometry!.Cell);
        }

        [Fact]
        public void A_lot_longer_one_way_takes_its_longer_side_of_cells_both_ways()
        {
            PanelSize box = LotGeometry.BoxFor(new PanelSize(Across(524), Down(537)), Lot(5, 8), LotStage.Play);

            Assert.Equal("512x534", Size(box));
        }

        [Fact]
        public void The_home_stage_leaves_12_units_for_the_face()
        {
            PanelSize box = LotGeometry.BoxFor(new PanelSize(Across(400), Down(412)), Lot(5, 5), LotStage.Home);

            Assert.Equal("396x408", Size(box));
        }

        [Fact]
        public void A_room_too_small_for_the_smallest_cells_gives_the_slot_for_them_all_the_same()
        {
            PanelSize box = LotGeometry.BoxFor(new PanelSize(Across(50), Down(50)), Lot(8, 8), LotStage.Play);

            Assert.Equal("72x94", Size(box));
        }

        private static LotSize Lot(int width, int height) =>
            LotSize.Of(width, height).TryGet(out LotSize size) ? size : throw new XunitException("The engine refuses this lot.");
    }
}
