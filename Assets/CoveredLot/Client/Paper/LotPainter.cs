using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Core.Pictures;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>What a pictured lot lies on, which says how its shadow falls. Closed set.</summary>
    internal enum LotGround
    {
        /// <summary>A ticket: one hard shadow (docs/design-q198/pick/a.js).</summary>
        Paper,

        /// <summary>The ground of a larger lot: two flat shadows, as the game's own slab casts (docs/design-q198/kit/more.js).</summary>
        Yard,
    }

    /// <summary>
    /// The light a piece of a pictured lot stands in: full, or so little that its colours are most of the way to the slab's own,
    /// its mark as black as in the light.
    /// </summary>
    internal readonly struct LotLight
    {
        /// <summary>How much of its colour a piece in the dark keeps.</summary>
        private const float KeptInTheDark = 0.36f;

        private LotLight(GroundFade top, GroundFade side)
        {
            Top = top;
            Side = side;
        }

        public static LotLight Full => new(top: GroundFade.None, side: GroundFade.None);

        /// <summary>The fade of a piece's top, towards the slab's top.</summary>
        public GroundFade Top { get; }

        /// <summary>The fade of its side, towards the slab's.</summary>
        public GroundFade Side { get; }

        public static LotLight DarkOn(GroundInk ground) => new(top: new GroundFade(ground.Top, KeptInTheDark), side: new GroundFade(ground.Face, KeptInTheDark));
    }

    /// <summary>Where a pictured lot lies: the upper left corner of its slab, how large its cells are, and how far the slab reaches past them.</summary>
    internal readonly struct LotPlace
    {
        /// <summary>The slab past the cells on a ticket, in cells.</summary>
        private const float RimOnPaper = 0.2f;

        /// <remarks>Every call names the cell and the rim, as two sizes side by side would swap unseen.</remarks>
        public LotPlace(Vector2 corner, float cell, float rim)
        {
            Corner = corner;
            Cell = cell;
            Rim = rim;
        }

        public Vector2 Corner { get; }

        public float Cell { get; }

        public float Rim { get; }

        /// <summary>The upper left corner of the first cell.</summary>
        public Vector2 Grid => Corner + (Vector2.one * Rim);

        /// <summary>How thick the slab is, seen under it.</summary>
        public float Thickness => Mathf.Max(4f, 0.16f * Cell);

        /// <summary>A lot on a ticket, its slab with this upper left corner.</summary>
        public static LotPlace OnPaper(Vector2 corner, float cell) => new(corner, cell, rim: RimOnPaper * cell);

        /// <summary>The size of a cell for a lot on a ticket whose slab is this wide.</summary>
        public static float CellOnPaper(float width, LotCells cells) => width / (cells.Across + (2f * RimOnPaper));

        /// <summary>The slab's top for this many cells.</summary>
        public Vector2 SizeFor(LotCells cells) => new Vector2((cells.Across * Cell) + (2f * Rim), (cells.Down * Cell) + (2f * Rim));

        /// <summary>The middle of a box this many cells large whose first cell this is.</summary>
        public Vector2 MiddleOf(int row, int column, LotCells box) => Grid + (new Vector2(column + (box.Across / 2f), row + (box.Down / 2f)) * Cell);
    }

    /// <summary>
    /// Draws a small lot as the pages picture it (docs/design-q198/kit/more.js, "lot"): its slab with the grid and the dashed
    /// bound, and the pieces and the pillars on it. Every measure is in cells but for the lines, which the design gives in units
    /// at a cell of 50.
    /// </summary>
    internal sealed class LotPainter
    {
        /// <summary>The design's own cell, whose lines are given in units.</summary>
        private const float DesignCell = 50f;

        /// <summary>The room between a piece and its cells' edges.</summary>
        private const float PieceGap = 0.07f;
        private const float PieceNose = 0.26f;

        /// <summary>How far in from a small tarp's edge its hem lies.</summary>
        private const float SmallHemInset = 0.08f;

        private readonly Ink _ink;

        /// <summary>The corners of a square: the grid's bound, and a pillar's top.</summary>
        private readonly Vector2[] _bound = new Vector2[4];
        private readonly Vector2[] _piece = new Vector2[6];
        private readonly Vector2[] _hem = new Vector2[6];
        private readonly HazardStripes _stripes = new();

        public LotPainter(Ink ink) => _ink = ink;

        /// <summary>A whole lot: its slab, its pillar and its pieces.</summary>
        public void Draw(MeshGenerationContext context, LotPlace place, PicturedLot lot, GroundInk ground, LotGround on)
        {
            DrawSlab(context, place, lot.Cells, ground, on);
            DrawLines(context.painter2D, place, lot.Cells, ground);
            DrawWhatStandsOn(context, place, lot);
        }

        /// <summary>The slab with its shadow, its thickness and its lines, on the ground every lot of the game has.</summary>
        public void DrawEmpty(MeshGenerationContext context, LotPlace place, LotCells cells)
        {
            DrawSlab(context, place, cells, _ink.Ground, LotGround.Paper);
            DrawLines(context.painter2D, place, cells, _ink.Ground);
        }

        /// <summary>The pillar and the pieces, without the ground they stand on.</summary>
        public void DrawWhatStandsOn(MeshGenerationContext context, LotPlace place, PicturedLot lot)
        {
            DrawPillar(context, place, PicturedLot.Pillar.Row, PicturedLot.Pillar.Column);
            foreach (PicturedPiece piece in lot.Pieces)
            {
                DrawPiece(context, place, piece);
            }
        }

        /// <summary>The lines between the cells and the dashes round them.</summary>
        public void DrawLines(Painter2D painter, LotPlace place, LotCells cells, GroundInk ground)
        {
            Vector2 start = place.Grid;
            float cell = place.Cell;
            float across = cells.Across * cell;
            float down = cells.Down * cell;
            float line = 1.5f * cell / DesignCell;
            for (int column = 1; column < cells.Across; column++)
            {
                Shapes.FillRect(painter, start.x + (column * cell) - (line / 2f), start.y, line, down, ground.Line);
            }

            for (int row = 1; row < cells.Down; row++)
            {
                Shapes.FillRect(painter, start.x, start.y + (row * cell) - (line / 2f), across, line, ground.Line);
            }

            SetSquare(start, new Vector2(across, down));
            painter.strokeColor = ground.Dash;
            painter.lineWidth = Mathf.Max(1f, line);
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedPolygon(painter, _bound, _bound.Length, Vector2.zero, Mathf.Max(3f, 6f * cell / DesignCell), Mathf.Max(2.5f, 5f * cell / DesignCell));
        }

        /// <summary>Sets a piece's outline about its own middle, for cells of this size, and gives its size.</summary>
        public static Vector2 Outline(Vector2[] into, PicturedPiece piece, float cell)
        {
            Vector2 size = SizeOf(piece, cell);
            Shapes.Nose(into, size.x, size.y, piece.Facing, PieceNose * cell);
            return size;
        }

        /// <summary>The size of a piece's top, for cells of this size.</summary>
        public static Vector2 SizeOf(PicturedPiece piece, float cell) =>
            new Vector2(piece.Cells.Across - (2f * PieceGap), piece.Cells.Down - (2f * PieceGap)) * cell;

        /// <summary>A piece: its shadow, its side, its top, its mark and its bevel.</summary>
        public void DrawPiece(MeshGenerationContext context, LotPlace place, PicturedPiece piece) => DrawPiece(context, place, piece, LotLight.Full);

        /// <summary>The same in this light.</summary>
        public void DrawPiece(MeshGenerationContext context, LotPlace place, PicturedPiece piece, LotLight light)
        {
            float cell = place.Cell;
            Vector2 middle = place.MiddleOf(piece.Row, piece.Column, piece.Cells);
            Vector2 size = Outline(_piece, piece, cell);
            if (piece.Colour.TryGet(out Swatch swatch))
            {
                float toTheBack = (piece.Length - 1) / 2f;
                DrawBody(context, middle, cell, light.Side.Of(_ink.SideOf(swatch)), light.Top.Of(_ink.TopOf(swatch)));
                DrawMark(context.painter2D, middle - (piece.Forward * toTheBack * cell), cell, swatch);
            }
            else
            {
                DrawBody(context, middle, cell, light.Side.Of(_ink.TarpSide), light.Top.Of(_ink.Tarp));
                TarpFolds.Draw(context.painter2D, middle, size, cell, light.Top.Of(_ink.TarpFold));
                DrawSmallHem(context.painter2D, middle, size, piece.Facing, cell);
            }

            DrawEdgeLight(context, middle, cell, light.Top);
        }

        /// <summary>
        /// A bare piece of any length that stands nose up, its top as large as this place, as the stats have one in a bay; its
        /// mark is in its last cell, as every piece's is.
        /// </summary>
        public void DrawStanding(MeshGenerationContext context, Rect top, Swatch swatch)
        {
            float cell = top.width / (1f - (2f * PieceGap));
            Shapes.Nose(_piece, top.width, top.height, Facing.North, PieceNose * cell);
            DrawBody(context, top.center, cell, _ink.SideOf(swatch), _ink.TopOf(swatch));
            DrawMark(context.painter2D, new Vector2(top.center.x, top.yMax - (top.width / 2f)), cell, swatch);
            DrawEdgeLight(context, top.center, cell, GroundFade.None);
        }

        /// <summary>A concrete pillar in the middle of its cell.</summary>
        public void DrawPillar(MeshGenerationContext context, LotPlace place, int row, int column)
        {
            float cell = place.Cell;
            Painter2D painter = context.painter2D;
            float unit = cell / DesignCell;
            float side = Mathf.Round(0.6f * cell);
            float depth = 0.18f * cell;
            Vector2 middle = place.MiddleOf(row, column, new LotCells(across: 1, down: 1));
            float x = middle.x - (side / 2f);
            float y = middle.y - (side / 2f);
            Shapes.FillRect(painter, x + (2f * unit), y + depth + (3f * unit), side, side, _ink.Shadow35);
            Shapes.FillRect(painter, x, y + depth - unit, side, side, _ink.PillarSide);
            _stripes.Draw(painter, new Rect(x, y + side - unit, side, depth), period: 8f * unit, _ink);
            Shapes.FillRect(painter, x, y, side, side, _ink.PillarTop);
            SetSquare(new Vector2(x, y), new Vector2(side, side));
            Bevel.Draw(context, _bound, _bound.Length, Vector2.zero, BevelInk.Of(_ink, GroundFade.None), 1.6f * unit);
            float ring = 0.22f * side;
            Shapes.StrokeRect(painter, x + ring, y + ring, side - (2f * ring), side - (2f * ring), _ink.PillarRing, 1.5f * unit);
        }

        /// <summary>What every piece is made of, in the outline that is set: its shadow, its side and its top.</summary>
        private void DrawBody(MeshGenerationContext context, Vector2 middle, float cell, Color side, Color top)
        {
            float depth = Mathf.Max(2.5f, 0.12f * cell);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle + new Vector2(0.04f * cell, depth + (0.06f * cell)), _ink.Shadow40);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle + new Vector2(0f, depth), side);
            Shapes.FillPolygon(context, _piece, _piece.Length, middle, top);
        }

        private void DrawMark(Painter2D painter, Vector2 at, float cell, Swatch swatch) =>
            Shapes.FillMark(painter, Palette.MarkOf(swatch), 0.16f * cell, at, _ink.Mark);

        private void DrawEdgeLight(MeshGenerationContext context, Vector2 middle, float cell, GroundFade fade) =>
            Bevel.Draw(context, _piece, _piece.Length, middle, BevelInk.Of(_ink, fade), Mathf.Max(0.9f, 0.032f * cell));

        /// <summary>The slab, its shadow and its thickness.</summary>
        private void DrawSlab(MeshGenerationContext context, LotPlace place, LotCells cells, GroundInk ground, LotGround on)
        {
            Painter2D painter = context.painter2D;
            Vector2 size = place.SizeFor(cells);
            float thickness = place.Thickness;
            float x = place.Corner.x;
            float y = place.Corner.y;
            switch (on)
            {
                case LotGround.Paper:
                    Shapes.FillRect(painter, x + (0.12f * place.Cell), y + (0.16f * place.Cell), size.x, size.y + thickness, _ink.Shadow30);
                    break;
                case LotGround.Yard:
                    float unit = place.Cell / DesignCell;
                    Shapes.FillRect(painter, x + (6f * unit), y + thickness + (14f * unit), size.x - (12f * unit), size.y, _ink.Shadow22);
                    Shapes.FillRect(painter, x + (2f * unit), y + thickness + (6f * unit), size.x - (4f * unit), size.y, _ink.Shadow32);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(on), on, "A lot casts no shadow on this.");
            }

            Shapes.FillRect(painter, x, y + 4f, size.x, size.y + thickness - 4f, ground.Face);
            Shapes.FillRect(painter, x, y + size.y, size.x, 1.5f, ground.Lip);
            Shapes.FillRect(painter, x, y, size.x, size.y, ground.Top);
            PatternPainter.Draw(context, ground, PatternPlace.OnASlab(place.Cell, cells, place.Rim), place.Grid);
            Shapes.FillRect(painter, x, y, size.x, 2f, ground.Rim);
        }

        /// <summary>The stitched hem of a tarp over one piece.</summary>
        private void DrawSmallHem(Painter2D painter, Vector2 middle, Vector2 size, Facing facing, float cell)
        {
            float inset = 2f * SmallHemInset * cell;
            Shapes.Nose(_hem, size.x - inset, size.y - inset, facing, (PieceNose - 0.05f) * cell);
            painter.strokeColor = _ink.TarpStitch;
            painter.lineWidth = Mathf.Max(0.8f, 0.02f * cell);
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedPolygon(painter, _hem, _hem.Length, middle, Mathf.Max(2f, 0.06f * cell), Mathf.Max(1.6f, 0.05f * cell));
        }

        private void SetSquare(Vector2 corner, Vector2 size)
        {
            _bound[0] = corner;
            _bound[1] = corner + new Vector2(size.x, 0f);
            _bound[2] = corner + size;
            _bound[3] = corner + new Vector2(0f, size.y);
        }
    }
}
