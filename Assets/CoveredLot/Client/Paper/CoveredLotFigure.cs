using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A lot as it lies on a ticket under one big tarp (docs/design-q198/kit/more.js, "lot" and "sheet"), with the shapes it
    /// lies on, its folds and its stitched hem. The day's lot shows the corners of its nine pieces at the tarp's edges; it is
    /// always the same picture, as the phone does not know the day's lot before the player starts it. The other one has
    /// nothing under its tarp and is as large as its place lets it be: the lot of a duel still to come. The sheet gives the
    /// figure its size; every measure below is in cells.
    /// </summary>
    public sealed class CoveredLotFigure : VisualElement
    {
        /// <summary>How far in from the grid's bound the tarp's edge lies, and how far its corners are cut.</summary>
        private const float TarpInset = 0.12f;
        private const float TarpCut = 0.5f;

        /// <summary>How thick the slab is, in cells, where they are large.</summary>
        private const float Thickness = 0.16f;

        /// <summary>The cells of the lot of a duel still to come, where its place is wider than high and where it is not.</summary>
        private static readonly LotCells Broad = new(across: 6, down: 4);
        private static readonly LotCells High = new(across: 4, down: 5);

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
        private readonly LotPainter _lot;
        private readonly bool _isTheDays;
        private readonly Vector2[] _tarp = new Vector2[8];
        private readonly Vector2[] _lump = new Vector2[8];

        /// <summary>The day's lot.</summary>
        public CoveredLotFigure(Ink ink)
            : this(ink, StyleNames.CoveredLot, isTheDays: true)
        {
        }

        private CoveredLotFigure(Ink ink, string className, bool isTheDays)
        {
            _ink = ink;
            _lot = new LotPainter(ink);
            _isTheDays = isTheDays;
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>The lot of a duel still to come.</summary>
        public static CoveredLotFigure StillToCome(Ink ink) => new(ink, StyleNames.BlankLot, isTheDays: false);

        private void Draw(MeshGenerationContext context)
        {
            Vector2 place = layout.size;
            if (!_ink.IsResolved || !(place.x > 0f) || !(place.y > 0f))
            {
                return;
            }

            LotCells cells = _isTheDays ? PicturedLot.Small.Cells : place.x > place.y ? Broad : High;
            LotPlace lot = InTheMiddleOf(place, cells);
            if (_isTheDays)
            {
                _lot.Draw(context, lot, PicturedLot.Small, _ink.Ground, LotGround.Paper);
            }
            else
            {
                _lot.DrawEmpty(context.painter2D, lot, cells);
            }

            DrawTarp(context, lot, cells);
        }

        /// <summary>The largest lot of these cells that the place holds, in its middle.</summary>
        private static LotPlace InTheMiddleOf(Vector2 place, LotCells cells)
        {
            LotPlace unit = LotPlace.OnPaper(Vector2.zero, 1f);
            Vector2 inCells = unit.SizeFor(cells);
            float cell = Mathf.Min(place.x / inCells.x, place.y / (inCells.y + Thickness));
            LotPlace lot = LotPlace.OnPaper(Vector2.zero, cell);
            Vector2 size = lot.SizeFor(cells) + new Vector2(0f, lot.Thickness);
            return LotPlace.OnPaper((place - size) / 2f, cell);
        }

        /// <summary>The big tarp: its shadow, its side and its top, the shapes under it, its folds, its hem and its bevel.</summary>
        private void DrawTarp(MeshGenerationContext context, LotPlace lot, LotCells cells)
        {
            float cell = lot.Cell;
            float width = (cells.Across - (2f * TarpInset)) * cell;
            float height = (cells.Down - (2f * TarpInset)) * cell;
            float side = 0.16f * cell;
            Vector2 middle = lot.MiddleOf(row: 0, column: 0, cells);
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
