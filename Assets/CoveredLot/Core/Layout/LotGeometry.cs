using System;
using System.Collections.Generic;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where the design draws a lot in its band (Covered Lot v2: covered-lot-game-v2.js, Stage2.layout), in whole panel
    /// units from the top-left corner of the element the band is measured in. The cells are square and touch, as the
    /// prototype's slab draws them: the largest whole side with the lot's longer side across the band's width less the
    /// slab's pad on both sides, and down the band's height less the pad on both sides and the room the slab's front face
    /// takes under it (<see cref="LotStage"/>). The lot is centred across the band, half a unit going to the right as the
    /// prototype's Math.round does, and sits a pad below the band's top. The prototype's other sizes follow from the cell,
    /// rounded half up as Math.round rounds them: the gap that insets a piece in its cells, the cut of its nose, the depth
    /// of its side, and the side of a pillar.
    /// </summary>
    public sealed class LotGeometry
    {
        private LotGeometry(PanelRect lot, int cell, int pad)
        {
            Lot = lot;
            Cell = cell;
            Pad = pad;
            Gap = Math.Max(3, RoundedShare(cell, 7));
            Nose = RoundedShare(cell, 26);
            Depth = Math.Max(4, Math.Min(7, RoundedShare(cell, 12)));
            PillarSide = RoundedShare(cell, 60);
        }

        /// <summary>
        /// The smallest cell the geometry lays out: a piece stands in from its cells by a gap of at least 3 units on each
        /// side, so a cell of 7 is the smallest whose inner side keeps a unit.
        /// </summary>
        public const int SmallestCell = 7;

        /// <summary>The lot's rectangle: its cells, which touch, without the slab around them.</summary>
        public PanelRect Lot { get; }

        /// <summary>The side of every cell.</summary>
        public int Cell { get; }

        /// <summary>The slab's margin around the lot, on every side.</summary>
        public int Pad { get; }

        /// <summary>How far a piece stands in from the edges of its cells: 7% of the cell, at least 3 (the prototype's g).</summary>
        public int Gap { get; }

        /// <summary>How far the cut corners of a piece's nose reach in: 26% of the cell (the prototype's k).</summary>
        public int Nose { get; }

        /// <summary>The depth of a piece's side face under its top: 12% of the cell, between 4 and 7 (the prototype's D).</summary>
        public int Depth { get; }

        /// <summary>The side of a pillar's top, centred in its cell: 60% of the cell.</summary>
        public int PillarSide { get; }

        /// <summary>The inner side of a piece's cells, the cell less the gap on both sides (the prototype's cs).</summary>
        public int Inner => Cell - (2 * Gap);

        /// <summary>The slab: the lot with the pad around it.</summary>
        public PanelRect Slab => new PanelRect(
            new HorizontalPanelUnits(Lot.X.Value - Pad),
            new VerticalPanelUnits(Lot.Y.Value - Pad),
            new PanelSize(new HorizontalPanelUnits(Lot.Size.Width.Value + (2 * Pad)), new VerticalPanelUnits(Lot.Size.Height.Value + (2 * Pad))));

        /// <summary>
        /// The lot in the band, with the largest cells that fit the stage's room, or None when the band has no room for the
        /// smallest cells (<see cref="SmallestCell"/>), as a band can before its first layout.
        /// </summary>
        public static Option<LotGeometry> Fit(PanelRect band, LotSize lot, LotStage stage)
        {
            int pad = PadOf(stage);
            int longer = Math.Max(lot.Width, lot.Height);
            int across = band.Size.Width.Value - (2 * pad);
            int down = band.Size.Height.Value - (2 * pad) - FaceRoomOf(stage);
            int cell = Math.Min(across, down) / longer;
            if (across < 0 || down < 0 || cell < SmallestCell)
            {
                return Option.None<LotGeometry>();
            }

            int width = cell * lot.Width;
            int height = cell * lot.Height;
            var rect = new PanelRect(
                new HorizontalPanelUnits(band.X.Value + HalfRoundedUp(band.Size.Width.Value - width)),
                new VerticalPanelUnits(band.Y.Value + pad),
                new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(height)));
            return Option.Some(new LotGeometry(rect, cell, pad));
        }

        /// <summary>
        /// The height of the play screen's lot band for the lot in a room this wide and at most this high: the prototype's
        /// band, 16 + n x cell + 22 with n the lot's longer side, for the largest cell that fits both the width less the
        /// pads and the height less the pads and the face. On a phone the width decides (cells of 66, 55, 47 and 41 for 5
        /// to 8 cells in the 348-unit band); a lower room makes the cells smaller, and a room too low for the smallest cells
        /// gives the band for the smallest cells all the same, which the screen then cannot fit.
        /// </summary>
        public static VerticalPanelUnits PlayBandHeight(HorizontalPanelUnits width, VerticalPanelUnits room, LotSize lot)
        {
            int pad = PadOf(LotStage.Play);
            int frame = (2 * pad) + FaceRoomOf(LotStage.Play);
            int longer = Math.Max(lot.Width, lot.Height);
            int cell = Math.Max(SmallestCell, Math.Min(width.Value - (2 * pad), room.Value - frame) / longer);
            return new VerticalPanelUnits(frame + (longer * cell));
        }

        /// <summary>
        /// The size of a lot's slot fitted as a box (design B's square and wide windows, Q174), as the Q173 designs' kit fits
        /// it: the largest cell for both the room's width less the pads and its height less the pads and the face, and the
        /// slot the lot's longer side of those cells with the pads around it, and the face's room under it. A room too small
        /// for the smallest cells gives the slot for the smallest cells all the same, as <see cref="PlayBandHeight"/> does.
        /// </summary>
        public static PanelSize BoxFor(PanelSize room, LotSize lot, LotStage stage)
        {
            int pad = PadOf(stage);
            int faceRoom = FaceRoomOf(stage);
            int longer = Math.Max(lot.Width, lot.Height);
            int cell = Math.Max(SmallestCell, Math.Min(room.Width.Value - (2 * pad), room.Height.Value - (2 * pad) - faceRoom) / longer);
            int side = (2 * pad) + (longer * cell);
            return new PanelSize(new HorizontalPanelUnits(side), new VerticalPanelUnits(side + faceRoom));
        }

        /// <summary>The rectangle of one cell, such as a pillar's, in the lot.</summary>
        public PanelRect CellRect(GridCell cell) => new PanelRect(
            new HorizontalPanelUnits(Lot.X.Value + (cell.Column.Value * Cell)),
            new VerticalPanelUnits(Lot.Y.Value + (cell.Row.Value * Cell)),
            new PanelSize(new HorizontalPanelUnits(Cell), new VerticalPanelUnits(Cell)));

        /// <summary>The rectangle a piece rests in: the cells of its box, inset by the gap on every side (the prototype's rest).</summary>
        public PanelRect PieceRect(GridBox box) => new PanelRect(
            new HorizontalPanelUnits(Lot.X.Value + (box.Column.Value * Cell) + Gap),
            new VerticalPanelUnits(Lot.Y.Value + (box.Row.Value * Cell) + Gap),
            new PanelSize(new HorizontalPanelUnits((box.Columns * Cell) - (2 * Gap)), new VerticalPanelUnits((box.Rows * Cell) - (2 * Gap))));

        /// <summary>Every cell's rectangle, row by row from the top-left, in the order of the engine's cell indexes.</summary>
        public ReadOnlyArray<PanelRect> CellRects(LotSize lot)
        {
            var cells = new List<PanelRect>();
            for (int index = 0; index < lot.CellCount; index++)
            {
                cells.Add(CellRect(new GridCell(new LotCell((byte)index), lot)));
            }

            return ReadOnlyArray.CopyOf(cells);
        }

        private static int PadOf(LotStage stage) => stage switch
        {
            LotStage.Play or LotStage.Home or LotStage.Replay => 8,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), "The design draws no lot on this stage."),
        };

        private static int FaceRoomOf(LotStage stage) => stage switch
        {
            LotStage.Play or LotStage.Replay => 22,
            LotStage.Home => 12,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), "The design draws no lot on this stage."),
        };

        /// <summary>The share of a non-negative whole value, in percent, rounded half up as JavaScript's Math.round rounds it.</summary>
        internal static int RoundedShare(int value, int percent) => ((value * percent) + 50) / 100;

        /// <summary>Half a non-negative whole value, rounded half up: the prototype's round of a margin halved.</summary>
        internal static int HalfRoundedUp(int value) => (value + 1) / 2;
    }
}
