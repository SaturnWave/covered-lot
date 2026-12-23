using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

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

    /// <summary>A piece of a pictured lot, two cells long: its first cell, which way it faces, and its colour, or a tarp over it.</summary>
    internal sealed class PicturedPiece
    {
        internal PicturedPiece(int row, int column, Facing facing, Option<Swatch> colour)
        {
            Row = row;
            Column = column;
            Facing = facing;
            Colour = colour;
        }

        public int Row { get; }

        public int Column { get; }

        public Facing Facing { get; }

        /// <summary>None for a piece still under a tarp of its own.</summary>
        public Option<Swatch> Colour { get; }

        /// <summary>The step of one from the piece's back to its nose, on a screen whose y runs down.</summary>
        internal Vector2 Forward => Facing switch
        {
            Facing.North => new Vector2(0f, -1f),
            Facing.East => new Vector2(1f, 0f),
            Facing.South => new Vector2(0f, 1f),
            Facing.West => new Vector2(-1f, 0f),
            _ => throw new ArgumentOutOfRangeException(nameof(Facing), "A piece has no way forward for this facing."),
        };
    }

    /// <summary>
    /// Draws a small lot as it lies on a ticket (docs/design-q198/kit/more.js, "lot", with the one hard shadow that
    /// pick/a.js gives it on paper): its slab with the grid and the dashed bound, and the pieces and the pillar on it. Every
    /// measure is in cells but for the lines, which the design gives in units at a cell of 50.
    /// </summary>
    internal sealed class LotOnPaper
    {
        /// <summary>The slab past the grid, on each side.</summary>
        public const float Rim = 0.2f;

        /// <summary>The design's own cell, whose lines are given in units.</summary>
        private const float DesignCell = 50f;

        /// <summary>The cells of a piece: each of the pictured lot's is a pair.</summary>
        private const int PieceLength = 2;

        /// <summary>The room between a piece and its cells' edges.</summary>
        private const float PieceGap = 0.07f;
        private const float PieceNose = 0.26f;

        /// <summary>How far in from a small tarp's edge its hem lies.</summary>
        private const float SmallHemInset = 0.08f;

        /// <summary>The nine pieces of the lot the design pictures wherever a lot lies on a ticket (docs/design-q198/kit/data.js, "pictureLot").</summary>
        public static readonly IReadOnlyList<PicturedPiece> Pieces = new[]
        {
            new PicturedPiece(row: 0, column: 0, Facing.West, Option.Some(Swatch.Blue)),
            new PicturedPiece(row: 0, column: 2, Facing.North, Option.Some(Swatch.Red)),
            new PicturedPiece(row: 0, column: 3, Facing.East, Option.Some(Swatch.Yellow)),
            new PicturedPiece(row: 1, column: 0, Facing.South, Option.Some(Swatch.Green)),
            new PicturedPiece(row: 1, column: 3, Facing.East, Option.None<Swatch>()),
            new PicturedPiece(row: 2, column: 1, Facing.West, Option.Some(Swatch.Yellow)),
            new PicturedPiece(row: 2, column: 4, Facing.South, Option.Some(Swatch.Red)),
            new PicturedPiece(row: 3, column: 0, Facing.West, Option.Some(Swatch.Pink)),
            new PicturedPiece(row: 3, column: 2, Facing.East, Option.Some(Swatch.Blue)),
        };

        /// <summary>The size of the lot those pieces stand on.</summary>
        public static readonly LotCells PicturedCells = new(across: 5, down: 4);

        private readonly Ink _ink;

        /// <summary>The corners of a square: the grid's bound, and a pillar's top.</summary>
        private readonly Vector2[] _bound = new Vector2[4];
        private readonly Vector2[] _piece = new Vector2[6];
        private readonly Vector2[] _hem = new Vector2[6];
        private readonly Vector2[] _stripe = new Vector2[4];

        public LotOnPaper(Ink ink) => _ink = ink;

        /// <summary>How thick the slab is at this size of a cell.</summary>
        public static float ThicknessAt(float cell) => Mathf.Max(4f, 0.16f * cell);

        /// <summary>The slab, its hard shadow on the paper, its thickness, its grid and its dashed bound; the corner is its upper left one.</summary>
        public void DrawSlab(Painter2D painter, Vector2 corner, LotCells cells, float cell)
        {
            float width = (cells.Across + (2f * Rim)) * cell;
            float height = (cells.Down + (2f * Rim)) * cell;
            float thickness = ThicknessAt(cell);
            float x = corner.x;
            float y = corner.y;
            Shapes.FillRect(painter, x + (0.12f * cell), y + (0.16f * cell), width, height + thickness, _ink.Shadow30);
            Shapes.FillRect(painter, x, y + 4f, width, height + thickness - 4f, _ink.SlabFace);
            Shapes.FillRect(painter, x, y + height, width, 1.5f, _ink.SlabLip);
            Shapes.FillRect(painter, x, y, width, height, _ink.SlabTop);
            Shapes.FillRect(painter, x, y, width, 2f, _ink.SlabRim);

            var start = new Vector2(x + (Rim * cell), y + (Rim * cell));
            float across = cells.Across * cell;
            float down = cells.Down * cell;
            float line = 1.5f * cell / DesignCell;
            for (int column = 1; column < cells.Across; column++)
            {
                Shapes.FillRect(painter, start.x + (column * cell) - (line / 2f), start.y, line, down, _ink.SlabLine);
            }

            for (int row = 1; row < cells.Down; row++)
            {
                Shapes.FillRect(painter, start.x, start.y + (row * cell) - (line / 2f), across, line, _ink.SlabLine);
            }

            _bound[0] = start;
            _bound[1] = start + new Vector2(across, 0f);
            _bound[2] = start + new Vector2(across, down);
            _bound[3] = start + new Vector2(0f, down);
            painter.strokeColor = _ink.SlabDash;
            painter.lineWidth = Mathf.Max(1f, line);
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedPolygon(painter, _bound, _bound.Length, Vector2.zero, Mathf.Max(3f, 6f * cell / DesignCell), Mathf.Max(2.5f, 5f * cell / DesignCell));
        }

        /// <summary>A piece on the slab with this upper left corner: its shadow, its side, its top, its mark and its bevel.</summary>
        public void DrawPiece(MeshGenerationContext context, Vector2 corner, float cell, PicturedPiece piece)
        {
            bool isUpright = piece.Facing is Facing.North or Facing.South;
            int across = isUpright ? 1 : PieceLength;
            int down = isUpright ? PieceLength : 1;
            Vector2 middle = corner + (new Vector2(Rim + piece.Column + (across / 2f), Rim + piece.Row + (down / 2f)) * cell);
            float width = (across - (2f * PieceGap)) * cell;
            float height = (down - (2f * PieceGap)) * cell;
            float side = Mathf.Max(2.5f, 0.12f * cell);
            bool isBare = piece.Colour.TryGet(out Swatch swatch);
            Shapes.Nose(_piece, width, height, piece.Facing, PieceNose * cell);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle + new Vector2(0.04f * cell, side + (0.06f * cell)), _ink.Shadow40);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle + new Vector2(0f, side), isBare ? _ink.SideOf(swatch) : _ink.TarpSide);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle, isBare ? _ink.TopOf(swatch) : _ink.Tarp);
            if (isBare)
            {
                float toTheBack = (PieceLength - 1) / 2f * cell;
                Shapes.FillMark(context.painter2D, Palette.MarkOf(swatch), 0.16f * cell, middle - (piece.Forward * toTheBack), _ink.Mark);
            }
            else
            {
                DrawSmallHem(context.painter2D, middle, width, height, piece.Facing, cell);
            }

            Bevel.Draw(context, _piece, _piece.Length, middle, BevelInk.Of(_ink, GroundFade.None), Mathf.Max(0.9f, 0.032f * cell));
        }

        /// <summary>A concrete pillar in the middle of its cell, on the slab with this upper left corner.</summary>
        public void DrawPillar(MeshGenerationContext context, Vector2 corner, float cell, int row, int column)
        {
            Painter2D painter = context.painter2D;
            float unit = cell / DesignCell;
            float side = Mathf.Round(0.6f * cell);
            float depth = 0.18f * cell;
            Vector2 middle = corner + (new Vector2(Rim + column + 0.5f, Rim + row + 0.5f) * cell);
            float x = middle.x - (side / 2f);
            float y = middle.y - (side / 2f);
            Shapes.FillRect(painter, x + (2f * unit), y + depth + (3f * unit), side, side, _ink.Shadow35);
            Shapes.FillRect(painter, x, y + depth - unit, side, side, _ink.PillarSide);
            DrawStripes(painter, new Rect(x, y + side - unit, side, depth), 8f * unit);
            Shapes.FillRect(painter, x, y, side, side, _ink.PillarTop);
            _bound[0] = new Vector2(x, y);
            _bound[1] = new Vector2(x + side, y);
            _bound[2] = new Vector2(x + side, y + side);
            _bound[3] = new Vector2(x, y + side);
            Bevel.Draw(context, _bound, _bound.Length, Vector2.zero, BevelInk.Of(_ink, GroundFade.None), 1.6f * unit);
            float ring = 0.22f * side;
            Shapes.StrokeRect(painter, x + ring, y + ring, side - (2f * ring), side - (2f * ring), _ink.PillarRing, 1.5f * unit);
        }

        /// <summary>The stitched hem of a tarp over one piece.</summary>
        private void DrawSmallHem(Painter2D painter, Vector2 middle, float width, float height, Facing facing, float cell)
        {
            float inset = 2f * SmallHemInset * cell;
            Shapes.Nose(_hem, width - inset, height - inset, facing, (PieceNose - 0.05f) * cell);
            painter.strokeColor = _ink.TarpStitch;
            painter.lineWidth = Mathf.Max(0.8f, 0.02f * cell);
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedPolygon(painter, _hem, _hem.Length, middle, Mathf.Max(2f, 0.06f * cell), Mathf.Max(1.6f, 0.05f * cell));
        }

        /// <summary>The hazard stripes round a pillar's foot, half of each period dark; each leans 45 degrees and is cut at the band's ends.</summary>
        private void DrawStripes(Painter2D painter, Rect band, float period)
        {
            Shapes.FillRect(painter, band.x, band.y, band.width, band.height, _ink.Hazard);

            // Turned 45 degrees, a period is this long across the band.
            float step = period * Mathf.Sqrt(2f);
            for (float from = band.xMin; from < band.xMax + band.height; from += step)
            {
                _stripe[0] = new Vector2(Mathf.Clamp(from, band.xMin, band.xMax), band.yMin);
                _stripe[1] = new Vector2(Mathf.Clamp(from + (step / 2f), band.xMin, band.xMax), band.yMin);
                _stripe[2] = new Vector2(Mathf.Clamp(from + (step / 2f) - band.height, band.xMin, band.xMax), band.yMax);
                _stripe[3] = new Vector2(Mathf.Clamp(from - band.height, band.xMin, band.xMax), band.yMax);
                painter.fillColor = _ink.Mark;
                painter.BeginPath();
                Shapes.Polygon(painter, _stripe, _stripe.Length, Vector2.zero);
                painter.Fill();
            }
        }
    }
}
