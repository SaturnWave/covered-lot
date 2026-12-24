using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// Draws the covered piece on the card for a new kind of tag once its nose has come out from under the tarp, so that its colour
    /// shows (docs/design-q198/pick/tag.html, "halfOut"): the cloth that lay over the nose is turned back over a leaning fold,
    /// pulled together, its underside up, in four facets. <see cref="HalfCoveredFigure"/> does it to a piece's back. The measures
    /// are the lot's cells, from the piece's middle along it and across it.
    /// </summary>
    internal static class NoseOutPiece
    {
        /// <summary>How far the cloth reaches past the piece, and how far from the middle it ends, along the piece and across it.</summary>
        private const float Past = 0.025f;
        private const float End = CoveredPiece.End + Past;
        private const float Edge = CoveredPiece.Edge + Past;
        private const float ClothNose = 0.275f;
        private const float ClothSide = 0.135f;

        /// <summary>Where the fold crosses the piece's middle, and how much of its way across it goes along: it leans by 11 degrees.</summary>
        private const float FoldAtTheMiddle = 0.3f;
        private const float Lean = -0.19438f;

        /// <summary>The cloth that is turned back is pulled together to this much of its length.</summary>
        private const float PulledTogether = 0.42f;
        private const float TurnedSide = 0.045f;

        /// <summary>The widths of the light along the cloth's edges, of that along the turned cloth's hem, and of the fold's shade on the piece.</summary>
        private const float ClothLight = 0.025f;
        private const float HemLight = 0.03f;
        private const float ShadeReaches = 0.12f;
        private const float ShadeAtTheFoot = 0.1f;

        /// <summary>The cloth's turn along the fold: where the light on it begins and ends, and the crease behind that, from the fold on.</summary>
        private const float LightFrom = -0.0153f;
        private const float LightTo = 0.0407f;
        private const float CreaseTo = 0.0713f;

        /// <summary>Where the facets of the turned cloth meet the fold, as shares of the way down it.</summary>
        private static readonly float[] Creases = { 0f, 0.27f, 0.5f, 0.73f, 1f };

        private static readonly Vector2 FoldHead = OnTheFold(-Edge);
        private static readonly Vector2 FoldFoot = OnTheFold(Edge);
        private static readonly ClothFold Fold = new(FoldHead, FoldFoot);

        private static readonly Vector2[] ShadeOnThePiece = AlongTheFold(0f, ShadeReaches, CoveredPiece.Edge);
        private static readonly Vector2[] ShadeOnItsSide =
        {
            new(FoldFoot.x, CoveredPiece.Edge), new(FoldFoot.x + ShadeReaches, CoveredPiece.Edge),
            new(FoldFoot.x + ShadeAtTheFoot, CoveredPiece.Edge + CoveredPiece.Side), new(FoldFoot.x, CoveredPiece.Edge + CoveredPiece.Side),
        };

        private static readonly Vector2[] Lying = LyingCloth(inset: 0f);
        private static readonly Vector2[] LyingBevel = LyingCloth(ClothLight / 2f);
        private static readonly Vector2[] LyingHem = HemOfTheLyingCloth();

        private static readonly Vector2[] TurnedHem = HemOfTheTurnedCloth();
        private static readonly Vector2[] Turned = new[] { FoldHead }.Concat(TurnedHem).Append(FoldFoot).ToArray();
        private static readonly Vector2[] LightOnTheHem = Shapes.ClipToConvex(Shapes.StrokeOutline(TurnedHem, HemLight), Turned, Turned.Length);
        private static readonly Vector2[] TurnedShade = Shapes.ClipToConvex(CellCloth.Moved(Turned, new Vector2(0.03f, 0.1f)), Lying, Lying.Length);
        private static readonly Vector2[][] Facets = FacetsOfTheTurnedCloth();

        private static readonly Vector2[] Turn = AlongTheFold(LightFrom, LightTo, Edge);
        private static readonly Vector2[] TurnSide = DownTheSide(LightFrom, LightTo);
        private static readonly Vector2[] Crease = AlongTheFold(LightTo, CreaseTo, Edge);
        private static readonly Vector2[] CreaseSide = DownTheSide(LightTo, CreaseTo);

        /// <param name="colour">The piece's own colour.</param>
        public static void Draw(MeshGenerationContext context, Ink ink, CellPlace place, Swatch colour)
        {
            CoveredPiece.DrawUnder(context, ink, place, ink.SideOf(colour));
            CellCloth.Fill(context, place, CoveredPiece.Top, Vector2.zero, ink.TopOf(colour));
            CoveredPiece.DrawBevel(context, ink, place);
            CellCloth.Fill(context, place, ShadeOnThePiece, Vector2.zero, ink.Shadow24);
            CellCloth.Fill(context, place, ShadeOnItsSide, Vector2.zero, ink.Shadow24);
            DrawLyingCloth(context, ink, place);
            DrawTurnedCloth(context, ink, place);
            CellCloth.Fill(context, place, Turn, Vector2.zero, ink.TarpTurn);
            CellCloth.Fill(context, place, TurnSide, Vector2.zero, ink.TarpFold);
            CellCloth.Fill(context, place, Crease, Vector2.zero, ink.TarpCrease);
            CellCloth.Fill(context, place, CreaseSide, Vector2.zero, ink.TarpCreaseSide);
        }

        private static void DrawLyingCloth(MeshGenerationContext context, Ink ink, CellPlace place)
        {
            CellCloth.Fill(context, place, Lying, new Vector2(0f, ClothSide), ink.TarpSide);
            CellCloth.Fill(context, place, Lying, Vector2.zero, ink.Tarp);
            Vector2[] edge = place.Of(LyingBevel);
            Bevel.Draw(context, edge, edge.Length, Vector2.zero, BevelInk.Of(ink, GroundFade.None), ClothLight * place.Cell);
            CellCloth.StitchHem(context.painter2D, ink, place, LyingHem, HemStitch.OverAPiece);
            CellCloth.Fill(context, place, TurnedShade, Vector2.zero, ink.Shadow24);
        }

        /// <summary>The facets lie on one of their colours, so that no gap shows between them.</summary>
        private static void DrawTurnedCloth(MeshGenerationContext context, Ink ink, CellPlace place)
        {
            CellCloth.Fill(context, place, Turned, new Vector2(0f, TurnedSide), ink.TarpSide);
            CellCloth.Fill(context, place, Turned, Vector2.zero, ink.TarpFacet(1));
            for (int facet = 0; facet < Facets.Length; facet++)
            {
                CellCloth.Fill(context, place, Facets[facet], Vector2.zero, ink.TarpFacet(facet));
            }

            CellCloth.Fill(context, place, LightOnTheHem, Vector2.zero, ink.TarpEdge);
        }

        // ----- the shapes, in cells -----

        /// <summary>The point of the fold this far across the piece.</summary>
        private static Vector2 OnTheFold(float across) => new(FoldAtTheMiddle + (across * Lean), across);

        /// <summary>The point of the fold this share of the way down it.</summary>
        private static Vector2 DownTheFold(float share) => Vector2.Lerp(FoldHead, FoldFoot, share);

        /// <summary>The cloth that still lies over the piece's back, this far in from its edges.</summary>
        private static Vector2[] LyingCloth(float inset)
        {
            float edge = Edge - inset;

            return new[] { new Vector2(inset - End, -edge), OnTheFold(-edge), OnTheFold(edge), new Vector2(inset - End, edge) };
        }

        /// <summary>The line that cloth's stitches follow, from the fold round the back to the fold.</summary>
        private static Vector2[] HemOfTheLyingCloth()
        {
            const float Hem = Edge - CoveredPiece.HemInset;
            const float Back = CoveredPiece.HemInset - End;

            return new[] { new Vector2(FoldHead.x, -Hem), new Vector2(Back, -Hem), new Vector2(Back, Hem), new Vector2(FoldFoot.x, Hem) };
        }

        /// <summary>The hem that lay round the piece's nose, turned over the fold with the rest of the cloth.</summary>
        private static Vector2[] HemOfTheTurnedCloth() => new[]
        {
            TurnedOver(End - ClothNose, -Edge), TurnedOver(End, ClothNose - Edge), TurnedOver(End, 0f), TurnedOver(End, Edge - ClothNose), TurnedOver(End - ClothNose, Edge),
        };

        /// <summary>A point of the flat cloth, pulled towards the fold and turned over it.</summary>
        private static Vector2 TurnedOver(float along, float across)
        {
            Vector2 fold = OnTheFold(across);

            return Fold.Mirror(fold + new Vector2((along - fold.x) * PulledTogether, 0f));
        }

        private static Vector2[][] FacetsOfTheTurnedCloth()
        {
            var facets = new Vector2[Creases.Length - 1][];
            for (int facet = 0; facet < facets.Length; facet++)
            {
                facets[facet] = new[] { DownTheFold(Creases[facet]), TurnedHem[facet], TurnedHem[facet + 1], DownTheFold(Creases[facet + 1]) };
            }

            return facets;
        }

        /// <summary>A band along the fold between these two distances from it, towards the nose, as far across the piece as this either way.</summary>
        private static Vector2[] AlongTheFold(float from, float to, float across)
        {
            var near = new Vector2(from, 0f);
            var far = new Vector2(to, 0f);

            return new[] { OnTheFold(-across) + near, OnTheFold(-across) + far, OnTheFold(across) + far, OnTheFold(across) + near };
        }

        /// <summary>The same band down the cloth's side, from the fold's foot.</summary>
        private static Vector2[] DownTheSide(float from, float to)
        {
            Vector2 near = FoldFoot + new Vector2(from, 0f);
            Vector2 far = FoldFoot + new Vector2(to, 0f);
            var down = new Vector2(0f, ClothSide);

            return new[] { near, far, far + down, near + down };
        }
    }
}
