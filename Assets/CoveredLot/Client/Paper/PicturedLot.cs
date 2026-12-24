using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using CoveredLot.Core.Pictures;
using UnityEngine;

namespace CoveredLot.Client.Paper
{
    /// <summary>How many cells a pictured lot has each way.</summary>
    internal readonly struct LotCells
    {
        /// <remarks>Every call names both counts (across: 5, down: 4), as two whole numbers side by side would swap unseen.</remarks>
        public LotCells(int across, int down)
        {
            Across = across;
            Down = down;
        }

        public int Across { get; }

        public int Down { get; }
    }

    /// <summary>A piece of a pictured lot: its first cell, which way it faces, its colour, or a tarp over it, and how many cells long it is.</summary>
    internal sealed class PicturedPiece
    {
        /// <summary>Most are a pair of cells; on a prize's board some are longer.</summary>
        public const int UsualLength = 2;

        internal PicturedPiece(int row, int column, Facing facing, Option<Swatch> colour, int length = UsualLength)
        {
            Row = row;
            Column = column;
            Facing = facing;
            Colour = colour;
            Length = length;
        }

        public int Row { get; }

        public int Column { get; }

        public Facing Facing { get; }

        /// <summary>None for a piece still under a tarp of its own.</summary>
        public Option<Swatch> Colour { get; }

        public int Length { get; }

        /// <summary>The cells it stands on.</summary>
        public LotCells Cells => Facing is Facing.North or Facing.South ? new LotCells(across: 1, down: Length) : new LotCells(across: Length, down: 1);

        /// <summary>The step of one from the piece's back to its nose, on a screen whose y runs down.</summary>
        internal Vector2 Forward => Facing switch
        {
            Facing.North => new Vector2(0f, -1f),
            Facing.East => new Vector2(1f, 0f),
            Facing.South => new Vector2(0f, 1f),
            Facing.West => new Vector2(-1f, 0f),
            _ => throw new ArgumentOutOfRangeException(nameof(Facing), "A piece has no way forward for this facing."),
        };

        /// <summary>Whether all of it stands within the first of these cells.</summary>
        internal bool FitsIn(LotCells cells) => Column + Cells.Across <= cells.Across && Row + Cells.Down <= cells.Down;
    }

    /// <summary>
    /// A lot as the pages picture one: always the same drawing, never a level or the day's lot. The smallest is the design's own
    /// (docs/design-q198/kit/data.js, "pictureLot"); the others add rows or columns to it where a place is larger.
    /// </summary>
    internal sealed class PicturedLot
    {
        /// <summary>The nine pieces of the design's own.</summary>
        private static readonly PicturedPiece[] SmallPieces =
        {
            Piece(row: 0, column: 0, Facing.West, Swatch.Blue),
            Piece(row: 0, column: 2, Facing.North, Swatch.Red),
            Piece(row: 0, column: 3, Facing.East, Swatch.Yellow),
            Piece(row: 1, column: 0, Facing.South, Swatch.Green),
            Covered(row: 1, column: 3, Facing.East),
            Piece(row: 2, column: 1, Facing.West, Swatch.Yellow),
            Piece(row: 2, column: 4, Facing.South, Swatch.Red),
            Piece(row: 3, column: 0, Facing.West, Swatch.Pink),
            Piece(row: 3, column: 2, Facing.East, Swatch.Blue),
        };

        /// <summary>What two more rows at its foot hold (docs/design-q198/pick/shop.html, "MORE_ROWS").</summary>
        private static readonly PicturedPiece[] RowsMore =
        {
            Piece(row: 4, column: 1, Facing.East, Swatch.Green),
            Piece(row: 5, column: 0, Facing.West, Swatch.Orange),
            Covered(row: 4, column: 3, Facing.South),
            Piece(row: 4, column: 4, Facing.North, Swatch.Yellow),
        };

        /// <summary>The pieces past the design's own on a lot that shows its ground, far enough apart to leave it bare (the same, "SHOWN").</summary>
        private static readonly PicturedPiece[] FarApart =
        {
            Piece(row: 4, column: 1, Facing.South, Swatch.Green),
            Piece(row: 5, column: 2, Facing.East, Swatch.Orange),
            Covered(row: 6, column: 3, Facing.East),
            Piece(row: 7, column: 0, Facing.West, Swatch.Yellow),
            Piece(row: 0, column: 6, Facing.North, Swatch.Green),
            Covered(row: 2, column: 5, Facing.East),
            Piece(row: 3, column: 5, Facing.South, Swatch.Yellow),
            Piece(row: 5, column: 5, Facing.East, Swatch.Pink),
        };

        /// <summary>The pieces left on a lot half emptied, so that the pattern of its ground is seen (the same, "HALF_EMPTY").</summary>
        private static readonly PicturedPiece[] HalfLeft =
        {
            Piece(row: 0, column: 0, Facing.West, Swatch.Blue),
            Piece(row: 0, column: 3, Facing.East, Swatch.Yellow),
            Piece(row: 1, column: 0, Facing.North, Swatch.Red),
            Covered(row: 2, column: 4, Facing.South),
            Piece(row: 3, column: 0, Facing.West, Swatch.Pink),
            Piece(row: 0, column: 6, Facing.North, Swatch.Green),
            Piece(row: 3, column: 5, Facing.East, Swatch.Orange),
            Piece(row: 5, column: 1, Facing.East, Swatch.Green),
            Piece(row: 6, column: 4, Facing.South, Swatch.Red),
            Piece(row: 6, column: 0, Facing.South, Swatch.Orange),
        };

        /// <summary>Those on one of three rows, over whose foot too few of the others end (the same, "LOW").</summary>
        private static readonly PicturedPiece[] HalfLeftOnThreeRows =
        {
            Piece(row: 0, column: 0, Facing.West, Swatch.Blue),
            Piece(row: 0, column: 3, Facing.East, Swatch.Yellow),
            Piece(row: 1, column: 0, Facing.South, Swatch.Red),
            Covered(row: 1, column: 4, Facing.South),
        };

        private PicturedLot(LotCells cells, IReadOnlyList<PicturedPiece> pieces)
        {
            Cells = cells;
            Pieces = pieces;
        }

        /// <summary>The design's own, five cells across and four down.</summary>
        public static PicturedLot Small { get; } = new(new LotCells(across: 5, down: 4), SmallPieces);

        /// <summary>The same with two more rows, for a place that is higher than wide.</summary>
        public static PicturedLot Taller { get; } = new(new LotCells(across: 5, down: 6), SmallPieces.Concat(RowsMore).ToArray());

        /// <summary>The cell of the one pillar, the same on every pictured lot.</summary>
        public static (int Row, int Column) Pillar { get; } = (2, 3);

        public LotCells Cells { get; }

        public IReadOnlyList<PicturedPiece> Pieces { get; }

        /// <summary>A lot of this size that leaves its ground bare past the design's own pieces.</summary>
        public static PicturedLot ShowingItsGround(LotCells cells) => With(SmallPieces.Concat(FarApart), cells);

        /// <summary>A lot of this size half emptied, so that the pattern of its ground is seen.</summary>
        public static PicturedLot HalfEmptied(LotCells cells) => With(cells.Down > 3 ? HalfLeft : HalfLeftOnThreeRows, cells);

        /// <summary>A lot of this size with those of the pieces that stand on it.</summary>
        public static PicturedLot With(IEnumerable<PicturedPiece> pieces, LotCells cells) =>
            new(cells, pieces.Where(piece => piece.FitsIn(cells)).ToArray());

        private static PicturedPiece Piece(int row, int column, Facing facing, Swatch swatch) => new(row, column, facing, Option.Some(swatch));

        private static PicturedPiece Covered(int row, int column, Facing facing) => new(row, column, facing, Option.None<Swatch>());
    }
}
