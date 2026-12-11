using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Layout;
using PuzzleCore;
using Xunit;
using static CoveredLot.Core.Tests.Support.LayoutDescriptions;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The exit dock's rail and wells in the user's design (Covered Lot v2: covered-lot-game-v2.js, Stage2.layout and
    /// drawBays) and the play screen's overlays (its startLevel). The pinned rails were worked out by the prototype's own
    /// JavaScript on the same bands: in the play screen's bays band (16 units in, 328 wide) four and five bays get 50-unit
    /// wells and six get 46; the home screen's band (344 wide) gives five 50-unit wells. In every band the wells are
    /// square, 6 units apart, the largest up to 50 that fit with 9 units of rim, the rail centred across the band with the
    /// odd unit on the left and 14 units below its top; the PAR flag's pole stands in the middle of the gap after the
    /// par's last well, and nowhere when the par takes every bay.
    /// </summary>
    public sealed class BayRailGeometryTests
    {
        [Fact]
        public void In_the_play_screen_s_bays_band_four_five_and_six_bays_lie_as_the_prototype_lays_them()
        {
            PanelRect band = Band(16, 700, 328, 96);

            Assert.Equal(
                new[]
                {
                    "4: rail (62,714,236x68), well 50, first (71,723,50x50), last (239,723,50x50), par 3 pole 236",
                    "5: rail (34,714,292x68), well 50, first (43,723,50x50), last (267,723,50x50), par 3 pole 208",
                    "6: rail (18,714,324x64), well 46, first (27,723,46x46), last (287,723,46x46), par 3 pole 180",
                },
                new[] { 4, 5, 6 }.Select(bays => Describe(FitOrFail(band, bays), 3)));
        }

        [Fact]
        public void The_home_screen_s_rail_of_five_bays_has_50_unit_wells_under_its_flag_at_200()
        {
            Assert.Equal("5: rail (26,338,292x68), well 50, first (35,347,50x50), last (259,347,50x50), par 3 pole 200", Describe(FitOrFail(Band(0, 324, 344, 84), 5), 3));
        }

        [Fact]
        public void In_every_band_the_wells_are_square_6_apart_the_largest_up_to_50_and_the_rail_centred_14_below_the_band_s_top()
        {
            var broken = new List<string>();
            foreach (PanelRect band in new[] { Band(16, 700, 328, 96), Band(0, 324, 344, 84), Band(212, 0, 328, 96), Band(0, 0, 120, 96) })
            {
                for (int bays = 1; bays <= 7; bays++)
                {
                    BayRailGeometry rail = FitOrFail(band, bays);
                    int room = band.Size.Width.Value - 18 - ((bays - 1) * 6);
                    if (rail.Well != Math.Min(50, room / bays))
                    {
                        broken.Add(Rect(band) + " " + Number(bays) + ": wells of " + Number(rail.Well));
                    }

                    for (int place = 0; place < bays; place++)
                    {
                        PanelRect well = rail.WellAt(place);
                        string expected = "(" + Number(rail.Rail.X.Value + 9 + (place * (rail.Well + 6))) + "," + Number(rail.Rail.Y.Value + 9) + ","
                            + Number(rail.Well) + "x" + Number(rail.Well) + ")";
                        if (Rect(well) != expected)
                        {
                            broken.Add(Rect(band) + " " + Number(bays) + ": well " + Number(place) + " is " + Rect(well) + ", not " + expected);
                        }
                    }

                    int left = rail.Rail.X.Value - band.X.Value;
                    int right = band.X.Value + band.Size.Width.Value - rail.Rail.X.Value - rail.Rail.Size.Width.Value;
                    bool spansWells = rail.Rail.Size.Width.Value == (bays * rail.Well) + ((bays - 1) * 6) + 18 && rail.Rail.Size.Height.Value == rail.Well + 18;
                    if (left < right || left > right + 1 || rail.Rail.Y.Value != band.Y.Value + 14 || !spansWells)
                    {
                        broken.Add(Rect(band) + " " + Number(bays) + ": rail " + Rect(rail.Rail));
                    }
                }
            }

            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        [Fact]
        public void The_par_flag_stands_after_the_par_s_last_well_and_nowhere_when_the_par_takes_every_bay()
        {
            BayRailGeometry rail = FitOrFail(Band(16, 700, 328, 96), 5);

            Assert.Equal(
                new[] { "1: 96", "2: 152", "3: 208", "4: 264", "5: none", "6: none" },
                new[] { 1, 2, 3, 4, 5, 6 }.Select(par => Number(par) + ": " + (rail.ParPoleX(par).TryGet(out HorizontalPanelUnits x) ? Number(x.Value) : "none")));
        }

        [Fact]
        public void A_band_too_narrow_for_wells_of_one_unit_gives_no_rail_and_no_bays_is_refused()
        {
            Assert.True(BayRailGeometry.Fit(Band(0, 0, 47, 96), 5).HasValue, "A 47-unit band does not fit five wells of one unit.");
            Assert.False(BayRailGeometry.Fit(Band(0, 0, 46, 96), 5).HasValue, "A 46-unit band fits five wells.");
            Assert.Throws<ArgumentOutOfRangeException>(() => BayRailGeometry.Fit(Band(0, 0, 328, 96), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => FitOrFail(Band(0, 0, 328, 96), 5).WellAt(5));
        }

        /// <summary>
        /// The overlays of the prototype's startLevel: the toast 14 units into the lot band, the fail card 120 units above
        /// the band's middle but never above 150, and the dim's opening from 6 units into the bays band: in design A's column
        /// the screen's foot from there down, the prototype's dim from the top to there.
        /// </summary>
        [Fact]
        public void The_toast_the_fail_card_and_the_dim_stand_where_the_prototype_puts_them()
        {
            PlayOverlays phone = PlayOverlays.For(ScreenLayout.Column, Band(6, 264, 348, 368), Band(16, 700, 328, 96), Screen(360, 800));
            PlayOverlays high = PlayOverlays.For(ScreenLayout.Column, Band(6, 100, 348, 300), Band(16, 790, 328, 96), Screen(360, 800));

            Assert.Equal("toast 278, fail card 328, lit (0,706,360x94)", "toast " + Number(phone.ToastTop.Value) + ", fail card " + Number(phone.FailCardTop.Value) + ", lit " + Rect(phone.Lit));
            Assert.Equal("toast 114, fail card 150, lit (0,796,360x4)", "toast " + Number(high.ToastTop.Value) + ", fail card " + Number(high.FailCardTop.Value) + ", lit " + Rect(high.Lit));
            Assert.Equal("(0,800,360x0)", Rect(PlayOverlays.For(ScreenLayout.Column, Band(6, 100, 348, 300), Band(16, 798, 328, 96), Screen(360, 800)).Lit));
        }

        /// <summary>
        /// In design B's layouts (Q174) the dim leaves the bays band alone lit, from 6 units into it: the lot or the side
        /// panel beside the bays stays dimmed behind the card.
        /// </summary>
        [Fact]
        public void In_design_B_the_dim_leaves_the_bays_alone_lit()
        {
            PlayOverlays square = PlayOverlays.For(ScreenLayout.Square, Band(16, 70, 512, 560), Band(82, 690, 380, 96), Screen(772, 800));
            PlayOverlays wide = PlayOverlays.For(ScreenLayout.Wide, Band(16, 16, 660, 768), Band(793, 660, 380, 96), Screen(1280, 800));

            Assert.Equal("square (82,696,380x90), wide (793,666,380x90)", "square " + Rect(square.Lit) + ", wide " + Rect(wide.Lit));
        }

        private static string Describe(BayRailGeometry rail, int par) =>
            Number(rail.Bays) + ": rail " + Rect(rail.Rail) + ", well " + Number(rail.Well) + ", first " + Rect(rail.WellAt(0)) + ", last "
            + Rect(rail.WellAt(rail.Bays - 1)) + ", par " + Number(par) + " pole " + (rail.ParPoleX(par).TryGet(out HorizontalPanelUnits x) ? Number(x.Value) : "none");

        private static PanelRect Band(int x, int y, int width, int height) => new(Across(x), Down(y), new PanelSize(Across(width), Down(height)));

        private static PanelSize Screen(int width, int height) => new(Across(width), Down(height));

        private static BayRailGeometry FitOrFail(PanelRect band, int bays) =>
            BayRailGeometry.Fit(band, bays).TryGet(out BayRailGeometry? rail)
                ? rail
                : throw new Xunit.Sdk.XunitException(Rect(band) + ": no rail for " + Number(bays) + " bays.");
    }
}
