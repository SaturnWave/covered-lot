using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// Draws the covered piece on the card for a new kind of tag, its nose to the right (docs/design-q198/pick/tag.html, "cloth"):
    /// the tarp over all of it, with a stitched hem, and its two folds clear of the tag that is tied to it. The measures are the
    /// lot's cells, from the piece's middle along it and across it.
    /// </summary>
    internal static class CoveredPiece
    {
        /// <summary>How far in from the cloth's edge its hem is sewn.</summary>
        public const float HemInset = 0.085f;

        /// <summary>How thick a piece is, seen under its top, and how wide the light along its edge is.</summary>
        public const float Side = 0.12f;
        public const float BevelWidth = 0.034f;

        /// <summary>The cut corners of its nose.</summary>
        public const float Nose = 0.26f;

        /// <summary>How far from its middle the piece ends, along it and across it: a little short of its cells' edges.</summary>
        public const float End = (NewTagCover.Length / 2f) - Gap;
        public const float Edge = 0.5f - Gap;
        private const float Gap = 0.07f;

        /// <summary>How much less the hem's corners are cut than the piece's.</summary>
        private const float HemCutsLess = 0.05f;
        private const float FoldWidth = 0.032f;

        private static readonly Vector2 ShadowFrom = new(0.04f, Side + 0.06f);

        /// <summary>Each fold: where it begins at the hem, the point that bends it, and where it ends at the hem across from there.</summary>
        private static readonly (Vector2 From, Vector2 Bend, Vector2 To)[] Folds =
        {
            (Across(-0.02f, HemInset - Edge), Across(-0.08f, 0.1f * Edge), Across(0.03f, Edge - HemInset)),
            (Across(0.24f, HemInset - Edge), Across(0.33f, -0.1f * Edge), Across(0.2f, Edge - HemInset)),
        };

        private static readonly Vector2[] Hem = Closed(Outline(HemInset, Nose - HemCutsLess));

        /// <summary>The outline of the piece's top.</summary>
        public static Vector2[] Top { get; } = Outline(inset: 0f, Nose);

        /// <summary>The shadow the piece throws on the slab, and its side.</summary>
        public static void DrawUnder(MeshGenerationContext context, Ink ink, CellPlace place, Color side)
        {
            CellCloth.Fill(context, place, Top, ShadowFrom, ink.Shadow40);
            CellCloth.Fill(context, place, Top, new Vector2(0f, Side), side);
        }

        public static void DrawBevel(MeshGenerationContext context, Ink ink, CellPlace place)
        {
            Vector2[] top = place.Of(Top);
            Bevel.Draw(context, top, top.Length, Vector2.zero, BevelInk.Of(ink, GroundFade.None), BevelWidth * place.Cell);
        }

        public static void Draw(MeshGenerationContext context, Ink ink, CellPlace place)
        {
            DrawUnder(context, ink, place, ink.TarpSide);
            CellCloth.Fill(context, place, Top, Vector2.zero, ink.Tarp);
            DrawFolds(context.painter2D, ink, place);
            CellCloth.StitchHem(context.painter2D, ink, place, Hem, HemStitch.OverAPiece);
            DrawBevel(context, ink, place);
        }

        private static void DrawFolds(Painter2D painter, Ink ink, CellPlace place)
        {
            painter.strokeColor = ink.TarpFold;
            painter.lineWidth = FoldWidth * place.Cell;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            foreach ((Vector2 from, Vector2 bend, Vector2 to) in Folds)
            {
                painter.MoveTo(place.At(from));
                painter.QuadraticCurveTo(place.At(bend), place.At(to));
            }

            painter.Stroke();
        }

        /// <summary>A point this share of the piece's length from its middle, and this far across it.</summary>
        private static Vector2 Across(float share, float across) => new(share * 2f * End, across);

        private static Vector2[] Outline(float inset, float cut)
        {
            var outline = new Vector2[6];
            Shapes.Nose(outline, 2f * (End - inset), 2f * (Edge - inset), Facing.East, cut);

            return outline;
        }

        /// <summary>The same points with the first again at the end, for a line that runs all the way round.</summary>
        private static Vector2[] Closed(Vector2[] outline)
        {
            var closed = new Vector2[outline.Length + 1];
            outline.CopyTo(closed, 0);
            closed[outline.Length] = outline[0];

            return closed;
        }
    }
}
