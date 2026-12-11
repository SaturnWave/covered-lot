using CoveredLot.Core.Layout;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The play screen's fit of its lot band over successive measures. The panel snaps each row's edges to its pixels, so the
    /// room the column's other rows leave moves with the band's own height. Form A's Level 88 (an 8x8 lot) left 332 units
    /// with a band of 334 in place and 334 with a band of 326, in a 748-unit column with the band 348 wide. Those rooms ask
    /// for each other's band, which the first test pins, so a fit that took every band asked for never settled.
    /// </summary>
    public sealed class LotBandFitTests
    {
        private static readonly PanelSize Column = new(Across(348), Down(748));

        [Fact]
        public void At_the_cell_boundary_of_an_8x8_lot_the_rooms_of_332_and_334_ask_for_bands_of_326_and_334()
        {
            Assert.Equal(326, LotGeometry.PlayBandHeight(Across(348), Down(332), EightByEight()).Value);
            Assert.Equal(334, LotGeometry.PlayBandHeight(Across(348), Down(334), EightByEight()).Value);
        }

        /// <summary>The measures of Level 88: with the design's 368 in place 334 is asked, then each band asks for the other.</summary>
        [Fact]
        public void In_one_column_two_bands_that_each_ask_for_the_other_settle_on_the_lower()
        {
            LotBandFit fit = LotBandFit.First(Column, Down(334));
            Assert.Equal(334, fit.Band.Value);

            fit = fit.Next(Column, Down(326));
            Assert.Equal(326, fit.Band.Value);

            for (int measure = 0; measure < 3; measure++)
            {
                fit = fit.Next(Column, Down(334));
                Assert.Equal(326, fit.Band.Value);
            }
        }

        [Fact]
        public void In_one_column_a_lower_band_asked_for_is_always_taken()
        {
            LotBandFit fit = LotBandFit.First(Column, Down(368)).Next(Column, Down(334)).Next(Column, Down(326));

            Assert.Equal(326, fit.Band.Value);
        }

        /// <summary>
        /// A level's first measure can read the rows of the level before (Q174's captures: Level 83 after Level 76 on a tablet
        /// upright), so the next measure is taken taller as well; from then on the band only gets lower.
        /// </summary>
        [Fact]
        public void A_first_fit_gives_way_to_the_next_measure_taller_or_lower_and_then_the_band_only_gets_lower()
        {
            LotBandFit fit = LotBandFit.First(Column, Down(326)).Next(Column, Down(366));
            Assert.Equal(366, fit.Band.Value);

            fit = fit.Next(Column, Down(374));
            Assert.Equal(366, fit.Band.Value);
        }

        /// <summary>A column of another size starts a fit afresh, whose first measure gives way to the next as a level's does.</summary>
        [Fact]
        public void A_column_of_another_size_starts_a_first_fit_again()
        {
            var unfolded = new PanelSize(Across(420), Down(748));

            LotBandFit fit = LotBandFit.First(Column, Down(326)).Next(Column, Down(318)).Next(unfolded, Down(334)).Next(unfolded, Down(366));

            Assert.Equal(366, fit.Band.Value);
            Assert.Equal(420, fit.Column.Width.Value);
        }

        /// <summary>The Fold's unfolding, or a column that grows taller: the band asked for in the new column is taken, taller or not.</summary>
        [Fact]
        public void A_column_of_another_size_takes_the_band_asked_for_taller_or_lower()
        {
            LotBandFit fit = LotBandFit.First(Column, Down(326));

            LotBandFit taller = fit.Next(new PanelSize(Across(348), Down(800)), Down(366));
            LotBandFit wider = fit.Next(new PanelSize(Across(420), Down(748)), Down(334));

            Assert.Equal(366, taller.Band.Value);
            Assert.Equal(800, taller.Column.Height.Value);
            Assert.Equal(334, wider.Band.Value);
            Assert.Equal(420, wider.Column.Width.Value);
        }

        private static LotSize EightByEight() =>
            LotSize.Of(8, 8).TryGet(out LotSize size) ? size : throw new XunitException("The engine refuses an 8x8 lot.");
    }
}
