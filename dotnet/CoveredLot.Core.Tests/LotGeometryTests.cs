using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using Xunit;
using Xunit.Sdk;
using static CoveredLot.Core.Tests.Support.LayoutDescriptions;
using static CoveredLot.Core.Tests.Support.Units;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The lot's geometry in the user's design (Covered Lot v2: covered-lot-game-v2.js, Stage2.layout, and the play
    /// screen's lot band), for every lot size the engine allows, 5x5 to 8x8 with width and height apart. The expected
    /// numbers of the pinned cases were worked out by the prototype's own JavaScript on the same bands
    /// (docs/design-v2/unity-plan.md), not by the code under test: on the play screen of a 360-unit panel the square lots
    /// get cells of 66, 55, 47 and 41 in bands of 368, 368, 367 and 366, the home screen's attract lot cells of 59. In every
    /// band the cells are square, touch, are the largest that fit, the lot is centred across the band (the odd unit on the
    /// left, as Math.round puts it) and stands a pad below its top; each piece's rectangle is its cells inset by the gap;
    /// and the sizes that follow from the cell round half up as Math.round does, for every cell from 1 to 120.
    /// </summary>
    public sealed class LotGeometryTests
    {
        /// <summary>The play screen's lot band on a 360-unit panel: 6 units in, 348 wide (the prototype's data-slot lot).</summary>
        private const int PlayBandX = 6;
        private const int PlayBandWidth = 348;

        /// <summary>Rooms for the play band: a phone's, which the width decides, a short one, and a wide panel's.</summary>
        private static readonly IReadOnlyList<PanelRect> Bands = new[]
        {
            Band(PlayBandX, 300, PlayBandWidth, 380),
            Band(PlayBandX, 120, PlayBandWidth, 300),
            Band(212, 120, 348, 420),
            Band(0, 0, 760, 600),
        };

        [Fact]
        public void In_every_band_every_lot_size_gets_square_cells_that_touch_on_a_lot_centred_across_the_band_a_pad_below_its_top()
        {
            var broken = new List<string>();
            int fitted = 0;
            foreach (PanelRect band in Bands)
            {
                foreach (LotSize lot in LotsOfEverySize.Sizes())
                {
                    LotGeometry geometry = FitOrFail(band, lot, LotStage.Play);
                    broken.AddRange(CellsOutOfGrid(geometry, lot).Select(problem => Where(lot, band) + problem));
                    broken.AddRange(LotOutOfPlace(geometry, band, lot).Select(problem => Where(lot, band) + problem));
                    fitted++;
                }
            }

            Assert.Equal(Bands.Count * 16, fitted);
            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        /// <summary>The cell is the largest whole side whose lot, with the pads and the face's room, fits the band both ways.</summary>
        [Fact]
        public void In_every_band_every_lot_size_gets_the_largest_cells_that_fit_with_the_slab_s_pad_and_face()
        {
            var broken = new List<string>();
            foreach (LotStage stage in new[] { LotStage.Play, LotStage.Home })
            {
                int faceRoom = stage == LotStage.Play ? 22 : 12;
                foreach (PanelRect band in Bands)
                {
                    foreach (LotSize lot in LotsOfEverySize.Sizes())
                    {
                        int cell = FitOrFail(band, lot, stage).Cell;
                        int longer = Math.Max(lot.Width, lot.Height);
                        bool fits = (longer * cell) + 16 <= band.Size.Width.Value && (longer * cell) + 16 + faceRoom <= band.Size.Height.Value;
                        bool oneMoreFits = (longer * (cell + 1)) + 16 <= band.Size.Width.Value && (longer * (cell + 1)) + 16 + faceRoom <= band.Size.Height.Value;
                        if (!fits || oneMoreFits)
                        {
                            broken.Add(stage.ToString() + " " + Where(lot, band) + "cells of " + Number(cell));
                        }
                    }
                }
            }

            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        /// <summary>
        /// The tiles of a plain level of each size, whose boxes stand in each corner and run both ways (LotsOfEverySize):
        /// each piece's rectangle is the box of its footprint's cells, as the engine gives it, inset by the gap.
        /// </summary>
        [Fact]
        public void In_every_band_the_rect_of_each_piece_is_its_cells_inset_by_the_gap_for_every_lot_size()
        {
            var broken = new List<string>();
            int compared = 0;
            foreach (LotSize lot in LotsOfEverySize.Sizes())
            {
                CatalogueEntry entry = LotsOfEverySize.Entry(lot);
                BoardPicture board = BoardPicture.Of(new GameSession(entry));
                foreach (PanelRect band in Bands)
                {
                    LotGeometry geometry = FitOrFail(band, lot, LotStage.Play);
                    foreach (TilePicture tile in board.Tiles)
                    {
                        string expected = Inset(BoxOfCells(geometry, lot, entry.Level.FootprintOf(tile.Piece)), geometry.Gap);
                        string actual = Rect(geometry.PieceRect(tile.Box));
                        if (actual != expected)
                        {
                            broken.Add(Where(lot, band) + "piece " + Number(tile.Piece.Value) + " is " + actual + ", its cells inset " + expected);
                        }

                        compared++;
                    }
                }
            }

            Assert.Equal(16 * Bands.Count * 6, compared);
            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        /// <summary>The prototype's lotBandH, 16 + n x floor(332 / n) + 22, laid out by Stage2.layout in the band at (6, 300).</summary>
        [Fact]
        public void On_a_phone_the_square_lots_get_cells_of_66_55_47_and_41_in_bands_of_368_368_367_and_366_as_the_prototype_lays_them()
        {
            var table = new List<string>();
            for (int side = LotSize.MinSide; side <= LotSize.MaxSide; side++)
            {
                LotSize lot = Square(side);
                VerticalPanelUnits height = LotGeometry.PlayBandHeight(Across(PlayBandWidth), Down(800), lot);
                LotGeometry geometry = FitOrFail(Band(PlayBandX, 300, PlayBandWidth, height.Value), lot, LotStage.Play);
                table.Add(lot.ToString() + ": band " + Number(height.Value) + ", cell " + Number(geometry.Cell) + ", gap " + Number(geometry.Gap)
                    + ", nose " + Number(geometry.Nose) + ", inner " + Number(geometry.Inner) + ", depth " + Number(geometry.Depth)
                    + ", pillar " + Number(geometry.PillarSide) + ", lot " + Rect(geometry.Lot));
            }

            Assert.Equal(
                new[]
                {
                    "5x5: band 368, cell 66, gap 5, nose 17, inner 56, depth 7, pillar 40, lot (15,308,330x330)",
                    "6x6: band 368, cell 55, gap 4, nose 14, inner 47, depth 7, pillar 33, lot (15,308,330x330)",
                    "7x7: band 367, cell 47, gap 3, nose 12, inner 41, depth 6, pillar 28, lot (16,308,329x329)",
                    "8x8: band 366, cell 41, gap 3, nose 11, inner 35, depth 5, pillar 25, lot (16,308,328x328)",
                },
                table);
        }

        /// <summary>The home screen's attract lot, Level 1 of form A (5x5), in the prototype's home stage of 344 x 324 with 12 units of face.</summary>
        [Fact]
        public void The_home_screen_s_5x5_attract_lot_gets_59_unit_cells_on_a_slab_311_units_wide()
        {
            LotGeometry geometry = FitOrFail(Band(0, 0, 344, 324), Square(5), LotStage.Home);

            Assert.Equal(
                "cell 59, gap 4, nose 15, inner 51, depth 7, pillar 35, lot (25,8,295x295), slab (17,0,311x311)",
                "cell " + Number(geometry.Cell) + ", gap " + Number(geometry.Gap) + ", nose " + Number(geometry.Nose) + ", inner "
                + Number(geometry.Inner) + ", depth " + Number(geometry.Depth) + ", pillar " + Number(geometry.PillarSide) + ", lot "
                + Rect(geometry.Lot) + ", slab " + Rect(geometry.Slab));
        }

        /// <summary>Lots whose width and height differ, in a band of 348 x 300: the longer side decides the cell, and each side keeps its own count.</summary>
        [Fact]
        public void A_lot_whose_sides_differ_takes_its_cell_from_its_longer_side_and_keeps_its_own_width_and_height()
        {
            PanelRect band = Band(PlayBandX, 120, PlayBandWidth, 300);

            Assert.Equal(
                new[] { "5x8: cell 32, lot (100,128,160x256)", "8x5: cell 32, lot (52,128,256x160)", "6x7: cell 37, lot (69,128,222x259)" },
                new[] { Lot(5, 8), Lot(8, 5), Lot(6, 7) }.Select(lot => lot.ToString() + ": cell " + Number(FitOrFail(band, lot, LotStage.Play).Cell)
                    + ", lot " + Rect(FitOrFail(band, lot, LotStage.Play).Lot)));
        }

        /// <summary>
        /// The prototype rounds with Math.round on JavaScript's doubles; the geometry rounds whole units half up. For every
        /// cell from the smallest, 7, to 120 they agree with exact decimal arithmetic rounded half away from zero, which the
        /// prototype's own doubles were checked against for the same cells when this test was written.
        /// </summary>
        [Fact]
        public void For_every_cell_from_7_to_120_the_gap_nose_depth_and_pillar_round_half_up_as_the_prototype_s_math_round()
        {
            var broken = new List<string>();
            for (int cell = LotGeometry.SmallestCell; cell <= 120; cell++)
            {
                int longer = 5;
                PanelRect band = Band(0, 0, (longer * cell) + 16, (longer * cell) + 38);
                LotGeometry geometry = FitOrFail(band, Square(longer), LotStage.Play);
                string actual = Number(geometry.Gap) + " " + Number(geometry.Nose) + " " + Number(geometry.Depth) + " " + Number(geometry.PillarSide);
                string expected = Number(Math.Max(3, Rounded(cell, 0.07m))) + " " + Number(Rounded(cell, 0.26m)) + " "
                    + Number(Math.Max(4, Math.Min(7, Rounded(cell, 0.12m)))) + " " + Number(Rounded(cell, 0.6m));
                if (geometry.Cell != cell || actual != expected)
                {
                    broken.Add("cell " + Number(cell) + " (fitted " + Number(geometry.Cell) + "): " + actual + ", expected " + expected);
                }
            }

            Assert.True(broken.Count == 0, string.Join("\n", broken));
        }

        /// <summary>
        /// The band for a room: on a phone the width decides; a lower room makes the cells smaller; and a room too low for
        /// the smallest cells gives the band of 7-unit cells, 38 units and 7 for each cell of the lot's longer side.
        /// </summary>
        [Fact]
        public void The_play_band_follows_the_width_on_a_phone_shrinks_with_a_low_room_and_never_goes_below_the_smallest_cells()
        {
            Assert.Equal(368, LotGeometry.PlayBandHeight(Across(348), Down(500), Square(6)).Value);
            Assert.Equal(368, LotGeometry.PlayBandHeight(Across(348), Down(368), Square(6)).Value);
            Assert.Equal(362, LotGeometry.PlayBandHeight(Across(348), Down(367), Square(6)).Value);
            Assert.Equal(278, LotGeometry.PlayBandHeight(Across(348), Down(280), Square(6)).Value);
            Assert.Equal(94, LotGeometry.PlayBandHeight(Across(348), Down(10), Square(8)).Value);
            Assert.Equal(366, LotGeometry.PlayBandHeight(Across(760), Down(366), Square(8)).Value);
        }

        /// <summary>
        /// A band with no room for cells of 7 units gives no geometry, as a band can before its first layout: a piece stands
        /// at least 3 units in from each side of its cells, so a 7-unit cell is the smallest that keeps a unit of it.
        /// </summary>
        [Fact]
        public void A_band_too_small_for_cells_of_seven_units_gives_no_geometry_and_the_smallest_that_fits_gives_seven_unit_cells()
        {
            LotSize narrowAndTall = Lot(5, 8);

            Assert.True(LotGeometry.Fit(Band(0, 0, 72, 94), narrowAndTall, LotStage.Play).TryGet(out LotGeometry? geometry), "A 72x94 band does not fit a 5x8 lot.");
            Assert.Equal((7, 1, "(19,8,35x56)"), (geometry.Cell, geometry.Inner, Rect(geometry.Lot)));
            Assert.False(LotGeometry.Fit(Band(0, 0, 71, 94), narrowAndTall, LotStage.Play).HasValue, "A 71x94 band fits a 5x8 lot.");
            Assert.False(LotGeometry.Fit(Band(0, 0, 72, 93), narrowAndTall, LotStage.Play).HasValue, "A 72x93 band fits a 5x8 lot.");
            Assert.False(LotGeometry.Fit(Band(0, 0, 0, 0), Square(8), LotStage.Home).HasValue, "A band of no units fits an 8x8 lot.");
        }

        private static int Rounded(int cell, decimal share) => (int)Math.Round(cell * share, MidpointRounding.AwayFromZero);

        /// <summary>The grid's rule: one square per cell, touching, the cell at row r and column c lying r and c cells from the lot's corner.</summary>
        private static IEnumerable<string> CellsOutOfGrid(LotGeometry geometry, LotSize lot)
        {
            ReadOnlyArray<PanelRect> cells = geometry.CellRects(lot);
            if (cells.Count != lot.CellCount)
            {
                yield return Number(cells.Count) + " cell rectangles for " + Number(lot.CellCount) + " cells";
                yield break;
            }

            for (int index = 0; index < lot.CellCount; index++)
            {
                var cell = new LotCell((byte)index);
                string expected = "(" + Number(geometry.Lot.X.Value + (lot.ColumnOf(cell).Value * geometry.Cell)) + ","
                    + Number(geometry.Lot.Y.Value + (lot.RowOf(cell).Value * geometry.Cell)) + "," + Number(geometry.Cell) + "x" + Number(geometry.Cell) + ")";
                string actual = Rect(cells[index]);
                if (actual != expected)
                {
                    yield return "cell " + Number(index) + " is " + actual + ", not " + expected;
                }
            }
        }

        /// <summary>
        /// The lot's rule: it is the box of its cells; it lies inside the band; it is centred across it, its left margin equal
        /// to its right one or a unit wider; it stands the pad below the band's top; and the slab is the lot with the pad round it.
        /// </summary>
        private static IEnumerable<string> LotOutOfPlace(LotGeometry geometry, PanelRect band, LotSize lot)
        {
            PanelRect rect = geometry.Lot;
            string cellsBox = BoxOf(geometry.CellRects(lot));
            if (Rect(rect) != cellsBox)
            {
                yield return "the lot is " + Rect(rect) + ", its cells " + cellsBox;
            }

            int left = rect.X.Value - band.X.Value;
            int right = band.X.Value + band.Size.Width.Value - rect.X.Value - rect.Size.Width.Value;
            if (left < right || left > right + 1 || right < geometry.Pad)
            {
                yield return "the lot " + Rect(rect) + " has margins left " + Number(left) + " and right " + Number(right);
            }

            if (rect.Y.Value != band.Y.Value + geometry.Pad)
            {
                yield return "the lot " + Rect(rect) + " is not a pad below the band's top " + Number(band.Y.Value);
            }

            string slab = "(" + Number(rect.X.Value - geometry.Pad) + "," + Number(rect.Y.Value - geometry.Pad) + ","
                + Number(rect.Size.Width.Value + (2 * geometry.Pad)) + "x" + Number(rect.Size.Height.Value + (2 * geometry.Pad)) + ")";
            if (Rect(geometry.Slab) != slab)
            {
                yield return "the slab is " + Rect(geometry.Slab) + ", not " + slab;
            }
        }

        private static string BoxOfCells(LotGeometry geometry, LotSize lot, ulong footprint)
        {
            ReadOnlyArray<PanelRect> cells = geometry.CellRects(lot);
            var held = new List<PanelRect>();
            for (int index = 0; index < cells.Count; index++)
            {
                if ((footprint & new LotCell((byte)index).Bit) != 0)
                {
                    held.Add(cells[index]);
                }
            }

            return BoxOf(held);
        }

        private static string BoxOf(IReadOnlyList<PanelRect> rects)
        {
            if (rects.Count == 0)
            {
                throw new XunitException("There are no rectangles to box.");
            }

            int left = rects.Min(rect => rect.X.Value);
            int top = rects.Min(rect => rect.Y.Value);
            int right = rects.Max(rect => rect.X.Value + rect.Size.Width.Value);
            int bottom = rects.Max(rect => rect.Y.Value + rect.Size.Height.Value);
            return "(" + Number(left) + "," + Number(top) + "," + Number(right - left) + "x" + Number(bottom - top) + ")";
        }

        /// <summary>A box written as Rect writes one, "(left,top,widthxheight)", inset by the gap on every side.</summary>
        private static string Inset(string box, int gap)
        {
            string[] parts = box.Trim('(', ')').Split(',', 'x');
            int[] values = parts.Select(part => int.Parse(part, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return "(" + Number(values[0] + gap) + "," + Number(values[1] + gap) + "," + Number(values[2] - (2 * gap)) + "x" + Number(values[3] - (2 * gap)) + ")";
        }

        private static LotSize Square(int side) => Lot(side, side);

        private static LotSize Lot(int width, int height) => LotsOfEverySize.Sizes().Single(size => size.Width == width && size.Height == height);

        private static PanelRect Band(int x, int y, int width, int height) => new(Across(x), Down(y), new PanelSize(Across(width), Down(height)));

        private static LotGeometry FitOrFail(PanelRect band, LotSize lot, LotStage stage) =>
            LotGeometry.Fit(band, lot, stage).TryGet(out LotGeometry? geometry)
                ? geometry
                : throw new XunitException(Where(lot, band) + "no geometry, though the smallest cells fit.");

        private static string Where(LotSize lot, PanelRect band) => lot.ToString() + " in " + Rect(band) + ": ";
    }
}
