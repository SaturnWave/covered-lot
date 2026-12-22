using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The day's lot as it lies on its ticket before the first try has ended (docs/design-q198/kit/more.js, "lot" and
    /// "sheet"): a slab of 5 by 4 cells with its grid and its dashed bound, nine pieces whose corners show at the edges, and
    /// one big tarp over them all, with the shapes it lies on, its folds and its stitched hem. It is always the same picture,
    /// as the phone does not know the day's lot before the player starts it. The sheet gives its size; every measure below is
    /// in cells, and a cell is what is left of the width.
    /// </summary>
    public sealed class CoveredLotFigure : VisualElement
    {
        private const int Columns = 5;
        private const int Rows = 4;

        /// <summary>The slab past the grid, on each side.</summary>
        private const float Rim = 0.2f;

        /// <summary>The cells of a piece: each of the nine is a pair.</summary>
        private const int PieceLength = 2;

        /// <summary>The room between a piece and its cells' edges.</summary>
        private const float PieceGap = 0.07f;
        private const float PieceNose = 0.26f;

        /// <summary>How far in from the grid's bound the tarp's edge lies, and how far its corners are cut.</summary>
        private const float TarpInset = 0.12f;
        private const float TarpCut = 0.5f;

        /// <summary>The design's own cell, whose lines are given in units.</summary>
        private const float DesignCell = 50f;

        private static readonly (int Row, int Column, Facing Facing, Option<Swatch> Colour)[] Pieces =
        {
            (0, 0, Facing.West, Option.Some(Swatch.Blue)),
            (0, 2, Facing.North, Option.Some(Swatch.Red)),
            (0, 3, Facing.East, Option.Some(Swatch.Yellow)),
            (1, 0, Facing.South, Option.Some(Swatch.Green)),
            (1, 3, Facing.East, Option.None<Swatch>()),
            (2, 1, Facing.West, Option.Some(Swatch.Yellow)),
            (2, 4, Facing.South, Option.Some(Swatch.Red)),
            (3, 0, Facing.West, Option.Some(Swatch.Pink)),
            (3, 2, Facing.East, Option.Some(Swatch.Blue)),
        };

        /// <summary>The shapes that lift the tarp, each its middle and its size as fractions of the tarp's.</summary>
        private static readonly Rect[] Lumps =
        {
            new(-0.27f, -0.24f, 0.3f, 0.13f),
            new(0.2f, -0.27f, 0.13f, 0.28f),
            new(-0.3f, 0.15f, 0.13f, 0.3f),
            new(0.02f, 0.05f, 0.28f, 0.13f),
            new(0.22f, 0.27f, 0.3f, 0.13f),
        };

        private readonly Ink _ink;
        private readonly Vector2[] _bound = new Vector2[4];
        private readonly Vector2[] _piece = new Vector2[6];
        private readonly Vector2[] _tarp = new Vector2[8];
        private readonly Vector2[] _lump = new Vector2[8];

        public CoveredLotFigure(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.CoveredLot);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float cell = layout.width / (Columns + (2f * Rim));
            if (!_ink.IsResolved || !(cell > 0f))
            {
                return;
            }

            DrawSlab(context.painter2D, cell);
            foreach ((int row, int column, Facing facing, Option<Swatch> colour) in Pieces)
            {
                DrawPiece(context, cell, row, column, facing, colour);
            }

            DrawTarp(context, cell);
        }

        /// <summary>The slab, its one hard shadow on the paper, its thickness, its grid and its dashed bound.</summary>
        private void DrawSlab(Painter2D painter, float cell)
        {
            float width = (Columns + (2f * Rim)) * cell;
            float height = (Rows + (2f * Rim)) * cell;
            float thickness = Mathf.Max(4f, 0.16f * cell);
            Shapes.FillRect(painter, 0.12f * cell, 0.16f * cell, width, height + thickness, _ink.Shadow30);
            Shapes.FillRect(painter, 0f, 4f, width, height + thickness - 4f, _ink.SlabFace);
            Shapes.FillRect(painter, 0f, height, width, 1.5f, _ink.SlabLip);
            Shapes.FillRect(painter, 0f, 0f, width, height, _ink.SlabTop);
            Shapes.FillRect(painter, 0f, 0f, width, 2f, _ink.SlabRim);

            float start = Rim * cell;
            float line = 1.5f * cell / DesignCell;
            for (int column = 1; column < Columns; column++)
            {
                Shapes.FillRect(painter, start + (column * cell) - (line / 2f), start, line, Rows * cell, _ink.SlabLine);
            }

            for (int row = 1; row < Rows; row++)
            {
                Shapes.FillRect(painter, start, start + (row * cell) - (line / 2f), Columns * cell, line, _ink.SlabLine);
            }

            _bound[0] = new Vector2(start, start);
            _bound[1] = new Vector2(start + (Columns * cell), start);
            _bound[2] = new Vector2(start + (Columns * cell), start + (Rows * cell));
            _bound[3] = new Vector2(start, start + (Rows * cell));
            painter.strokeColor = _ink.SlabDash;
            painter.lineWidth = Mathf.Max(1f, line);
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedPolygon(painter, _bound, _bound.Length, Vector2.zero, Mathf.Max(3f, 6f * cell / DesignCell), Mathf.Max(2.5f, 5f * cell / DesignCell));
        }

        /// <summary>A piece from its first cell on: its shadow, its side, its top and its bevel. The tarp lies over its mark, so it has none.</summary>
        private void DrawPiece(MeshGenerationContext context, float cell, int row, int column, Facing facing, Option<Swatch> colour)
        {
            bool isUpright = facing is Facing.North or Facing.South;
            int across = isUpright ? 1 : PieceLength;
            int down = isUpright ? PieceLength : 1;
            var middle = new Vector2(Rim + column + (across / 2f), Rim + row + (down / 2f)) * cell;
            float side = Mathf.Max(2.5f, 0.12f * cell);
            bool isBare = colour.TryGet(out Swatch swatch);
            Shapes.Nose(_piece, (across - (2f * PieceGap)) * cell, (down - (2f * PieceGap)) * cell, facing, PieceNose * cell);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle + new Vector2(0.04f * cell, side + (0.06f * cell)), _ink.Shadow40);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle + new Vector2(0f, side), isBare ? _ink.SideOf(swatch) : _ink.TarpSide);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle, isBare ? _ink.TopOf(swatch) : _ink.Tarp);
            Bevel.Draw(context, _piece, _piece.Length, middle, BevelInk.Of(_ink, GroundFade.None), Mathf.Max(0.9f, 0.032f * cell));
        }

        /// <summary>The big tarp: its shadow, its side and its top, the shapes under it, its folds, its hem and its bevel.</summary>
        private void DrawTarp(MeshGenerationContext context, float cell)
        {
            float width = (Columns - (2f * TarpInset)) * cell;
            float height = (Rows - (2f * TarpInset)) * cell;
            float side = 0.16f * cell;
            var middle = new Vector2(Rim + (Columns / 2f), Rim + (Rows / 2f)) * cell;
            SetAbout(_tarp, Vector2.zero, width, height, TarpCut * cell);
            Shapes.FillPolygon(context, _tarp, _tarp.Length, middle + new Vector2(0.05f * cell, side + (0.1f * cell)), _ink.Shadow40);
            Shapes.FillPolygon(context, _tarp, _tarp.Length, middle + new Vector2(0f, side), _ink.TarpSide);
            Shapes.FillPolygon(context, _tarp, _tarp.Length, middle, _ink.Tarp);
            foreach (Rect lump in Lumps)
            {
                SetAbout(_lump, new Vector2(lump.x * width, lump.y * height), lump.width * width, lump.height * height, 0.1f * cell);
                Shapes.FillPolygon(context, _lump, _lump.Length, middle + new Vector2(0f, 0.07f * cell), _ink.LumpSide);
                Shapes.FillPolygon(context, _lump, _lump.Length, middle, _ink.LumpTop);
            }

            DrawFolds(context.painter2D, middle, width, height, cell);
            DrawHem(context.painter2D, middle, width, height, cell);
            Bevel.Draw(context, _tarp, _tarp.Length, middle, BevelInk.Of(_ink, GroundFade.None), Mathf.Max(1.2f, 0.04f * cell));
        }

        /// <summary>The three folds in the cloth, each a bend from near the tarp's edge.</summary>
        private void DrawFolds(Painter2D painter, Vector2 middle, float width, float height, float cell)
        {
            float edge = 0.2f * cell;
            painter.strokeColor = _ink.TarpFold;
            painter.lineWidth = Mathf.Max(1.2f, 0.04f * cell);
            painter.lineCap = LineCap.Round;
            Fold(
                new Vector2((-width / 2f) + edge, -0.06f * height),
                new Vector2(-0.1f * width, -0.13f * height),
                new Vector2(0.1f * width, -0.09f * height));
            Fold(
                new Vector2(0.3f * width, (-height / 2f) + edge),
                new Vector2(0.4f * width, -0.2f * height),
                new Vector2(0.37f * width, 0.08f * height));
            Fold(
                new Vector2(-0.16f * width, (height / 2f) - edge),
                new Vector2(-0.12f * width, 0.3f * height),
                new Vector2(-0.17f * width, 0.18f * height));
            painter.lineCap = LineCap.Butt;

            void Fold(Vector2 from, Vector2 bend, Vector2 to)
            {
                painter.BeginPath();
                painter.MoveTo(middle + from);
                painter.QuadraticCurveTo(middle + bend, middle + to);
                painter.Stroke();
            }
        }

        /// <summary>The stitched hem, inside the tarp's edge.</summary>
        private void DrawHem(Painter2D painter, Vector2 middle, float width, float height, float cell)
        {
            const float inset = 0.12f;
            SetAbout(_lump, Vector2.zero, width - (2f * inset * cell), height - (2f * inset * cell), (TarpCut - 0.07f) * cell);
            painter.strokeColor = _ink.TarpStitch;
            painter.lineWidth = Mathf.Max(1f, 0.03f * cell);
            Shapes.StrokeDashedPolygon(painter, _lump, _lump.Length, middle, Mathf.Max(3f, 0.1f * cell), Mathf.Max(2.4f, 0.08f * cell));
        }

        /// <summary>Sets the corners of a box with cut corners about this middle.</summary>
        private static void SetAbout(Vector2[] into, Vector2 middle, float width, float height, float cut) =>
            Shapes.Octagon(into, middle.x - (width / 2f), middle.y - (height / 2f), width, height, cut);
    }
}
