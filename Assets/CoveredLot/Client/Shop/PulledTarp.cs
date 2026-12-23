using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>What still shows through a tarp of the thing under it: a lump, placed and sized in shares of the cloth, its nose turned one way.</summary>
    internal readonly struct ClothLump
    {
        public ClothLump(Rect place, Facing facing)
        {
            Place = place;
            Facing = facing;
        }

        public Rect Place { get; }

        public Facing Facing { get; }
    }

    /// <summary>
    /// Draws a big tarp pulled half off what it covers (docs/design-q198/pick/b.js, "pulled"): its far side lies flat, and its
    /// near edge is lifted in waves over the goods that stand in front of it. Its lines, its thickness and its cut corners are
    /// given in a unit that grows with the drawing.
    /// </summary>
    internal sealed class PulledTarp
    {
        private const float Thickness = 10f;
        private const float Cut = 24f;
        private const float HemInset = 9f;

        /// <summary>How far a fold runs up from the near edge, and how much room it needs to be drawn at all.</summary>
        private const float LongestFold = 30f;
        private const float ShortestFold = 16f;

        /// <summary>A lump's cut nose, as a share of its lesser side, and how far down its own side shows.</summary>
        private const float LumpNose = 0.26f;
        private const float LumpSide = 5f;

        /// <summary>The waves of the near edge from the right: how far across the cloth each point lies, and how far over the cloth's lowest one.</summary>
        private static readonly Vector2[] Waves =
        {
            new(1f, 7f), new(0.78f, 0f), new(0.53f, 8f), new(0.27f, 1f), new(0f, 9f),
        };

        private readonly Ink _ink;
        private readonly Vector2[] _edge = new Vector2[Waves.Length];
        private readonly Vector2[] _cloth = new Vector2[4 + Waves.Length];
        private readonly Vector2[] _side = new Vector2[2 * Waves.Length];
        private readonly Vector2[] _hem = new Vector2[6];
        private readonly Vector2[] _edgeHem = new Vector2[Waves.Length];
        private readonly Vector2[] _lump = new Vector2[6];

        /// <summary>What lies over the cloth's lowest point: the rest of a lump is under the cloth's side.</summary>
        private readonly Vector2[] _over = new Vector2[4];

        public PulledTarp(Ink ink) => _ink = ink;

        /// <summary>Draws the cloth this large, from the place's upper left corner on; its side and its shadow come under it.</summary>
        /// <param name="unit">The size of the drawing's unit.</param>
        /// <param name="foldRoom">How far up from its near edge its folds may run, so that they stay clear of words on the cloth. Without the room for a fold there is none.</param>
        /// <param name="lumps">What shows through it.</param>
        /// <remarks>Every call names the unit and the folds' room, as two sizes side by side would swap unseen.</remarks>
        public void Draw(MeshGenerationContext context, Vector2 size, float unit, float foldRoom, IReadOnlyList<ClothLump> lumps)
        {
            SetCloth(size, unit);
            Shapes.FillPolygon(context, _cloth, _cloth.Length, new Vector2(3f, Thickness + 10f) * unit, _ink.Shadow42);
            Shapes.FillPolygon(context, _cloth, _cloth.Length, Vector2.zero, _ink.Tarp);
            SetOver(size);
            foreach (ClothLump lump in lumps)
            {
                DrawLump(context, lump, size, unit);
            }

            DrawFolds(context.painter2D, Mathf.Min(LongestFold * unit, foldRoom), unit);
            DrawHem(context.painter2D, size, unit);

            // The side comes after what lies on the cloth, and hides what of it runs past the near edge.
            ClothDetails.SideUnder(_side, _edge, Thickness * unit);
            Shapes.FillPolygon(context, _side, _side.Length, Vector2.zero, _ink.TarpSide);
            Bevel.Draw(context, _cloth, _cloth.Length, Vector2.zero, BevelInk.Of(_ink, GroundFade.None), 2f * unit);
            ClothDetails.LightEdge(context.painter2D, _ink, _edge, 2.2f * unit);
        }

        private void SetCloth(Vector2 size, float unit)
        {
            float cut = Cut * unit;
            _cloth[0] = new Vector2(0f, cut);
            _cloth[1] = new Vector2(cut, 0f);
            _cloth[2] = new Vector2(size.x - cut, 0f);
            _cloth[3] = new Vector2(size.x, cut);
            for (int wave = 0; wave < Waves.Length; wave++)
            {
                _edge[wave] = new Vector2(Waves[wave].x * size.x, size.y - (Waves[wave].y * unit));
                _cloth[4 + wave] = _edge[wave];
            }
        }

        private void SetOver(Vector2 size)
        {
            _over[0] = Vector2.zero;
            _over[1] = new Vector2(size.x, 0f);
            _over[2] = size;
            _over[3] = new Vector2(0f, size.y);
        }

        private void DrawLump(MeshGenerationContext context, ClothLump lump, Vector2 size, float unit)
        {
            Vector2 large = lump.Place.size * size;
            Vector2 middle = lump.Place.center * size;
            Shapes.Nose(_lump, large.x, large.y, lump.Facing, LumpNose * Mathf.Min(large.x, large.y));
            DrawOver(context, middle + new Vector2(0f, LumpSide * unit), _ink.LumpSide);
            DrawOver(context, middle, _ink.LumpTop);
        }

        /// <summary>Fills the lump about this middle, as far down as the cloth reaches.</summary>
        private void DrawOver(MeshGenerationContext context, Vector2 middle, Color colour)
        {
            var placed = new Vector2[_lump.Length];
            for (int index = 0; index < _lump.Length; index++)
            {
                placed[index] = middle + _lump[index];
            }

            Vector2[] shown = Shapes.ClipToConvex(placed, _over, _over.Length);
            if (shown.Length > 0)
            {
                Shapes.FillPolygon(context, shown, shown.Length, Vector2.zero, colour);
            }
        }

        /// <summary>A fold runs up from each of the near edge's points but its ends, each leaning away from the middle one.</summary>
        private void DrawFolds(Painter2D painter, float length, float unit)
        {
            if (length < ShortestFold * unit)
            {
                return;
            }

            painter.strokeColor = _ink.TarpFold;
            painter.lineWidth = 2f * unit;
            painter.lineCap = LineCap.Round;
            for (int fold = 1; fold < _edge.Length - 1; fold++)
            {
                int lean = fold - 2;
                Vector2 from = _edge[fold];
                painter.BeginPath();
                painter.MoveTo(from);
                painter.QuadraticCurveTo(from + new Vector2(lean * 9f * unit, -0.47f * length), from + new Vector2(lean * 4f * unit, -length));
                painter.Stroke();
            }
        }

        /// <summary>The stitches along the cloth's far side and its ends, and along its near edge.</summary>
        private void DrawHem(Painter2D painter, Vector2 size, float unit)
        {
            float inset = HemInset * unit;
            float cut = (Cut * unit) + (ClothDetails.HemCut * inset);
            _hem[0] = new Vector2(inset, size.y);
            _hem[1] = new Vector2(inset, cut);
            _hem[2] = new Vector2(cut, inset);
            _hem[3] = new Vector2(size.x - cut, inset);
            _hem[4] = new Vector2(size.x - inset, cut);
            _hem[5] = new Vector2(size.x - inset, size.y);
            ClothDetails.Stitch(painter, _ink, _hem, unit);
            for (int wave = 0; wave < _edge.Length; wave++)
            {
                _edgeHem[wave] = _edge[wave] - new Vector2(0f, inset);
            }

            ClothDetails.Stitch(painter, _ink, _edgeHem, unit);
        }
    }
}
