using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// What Insight does, as a picture (docs/design-q198/pick/insight.html, "peek"): a piece half out from under its tarp, so that
    /// its colour and its mark show. The cloth still lies over the piece's nose, hemmed and creased, and the half that lay over
    /// its back is folded back over it, its underside up, in four facets. The measures are the lot's cells, from the piece's
    /// middle along it and across it; the figure's width gives the cell, and the cloth stands on the figure's foot.
    /// </summary>
    internal sealed class HalfCoveredFigure : VisualElement
    {
        private const float PieceLength = 1.86f;
        private const float PieceBreadth = 0.86f;
        private const float PieceNose = 0.26f;
        private const float PieceSide = 0.12f;
        private const float MarkScale = 0.16f;

        /// <summary>The cloth's cut corners at the piece's nose, its thickness, and how far it reaches past the piece.</summary>
        private const float ClothNose = 0.275f;
        private const float ClothSide = 0.135f;
        private const float Past = 0.025f;

        /// <summary>How far from the middle the cloth ends, along the piece and across it.</summary>
        private const float End = (PieceLength / 2f) + Past;
        private const float Edge = (PieceBreadth / 2f) + Past;

        /// <summary>Where the fold crosses the piece's middle, and how much of its way across it goes along: it leans by 11 degrees.</summary>
        private const float FoldAtTheMiddle = 0.05f;
        private const float Lean = 0.19438f;

        /// <summary>The half that is folded back is bunched to half its length: this far from the fold to its hem.</summary>
        private const float Bunched = 0.5f;
        private const float FoldedLength = (FoldAtTheMiddle + End) * Bunched;
        private const float FoldedSide = 0.035f;

        private const float BevelWidth = 0.018f;
        private const float LightWidth = 0.02f;
        private const float CreaseWidth = 0.026f;

        /// <summary>
        /// The hem: how far in from the cloth's edges it is sewn, its thread's width, how far apart its stitches are, and the
        /// part of that a stitch fills.
        /// </summary>
        private const float HemInset = 0.085f;
        private const float Thread = 0.019f;
        private const float StitchPitch = 0.11f;
        private const float StitchShare = 0.06f / StitchPitch;

        /// <summary>The kinks of the folded half's hem: how far down the fold each one is, and how far out from it, as shares.</summary>
        private static readonly (float Down, float Out)[] Kinks = { (0f, 1f), (0.24f, 0.94f), (0.5f, 1.02f), (0.77f, 0.93f), (1f, 1.01f) };

        /// <summary>Where the facets of the folded half meet the fold, as shares of the way down it.</summary>
        private static readonly float[] Creases = { 0f, 0.3f, 0.52f, 0.74f, 1f };

        private static readonly Vector2 FoldHead = OnTheFold(-Edge);
        private static readonly Vector2 FoldFoot = OnTheFold(Edge);
        private static readonly ClothFold Fold = new(FoldHead, FoldFoot);

        private static readonly Vector2[] Piece = PieceTop(inset: 0f);
        private static readonly Vector2[] PieceBevel = PieceTop(BevelWidth / 2f);
        private static readonly Vector2[] ShadeOnThePiece = ShadeOfTheFold();
        private static readonly Vector2[] ShadeOnItsSide = ShadeDownTheSide();

        private static readonly Vector2[] Lying = LyingHalf(inset: 0f);
        private static readonly Vector2[] LyingBevel = LyingHalf(BevelWidth / 2f);
        private static readonly Vector2[] LyingHem = HemOfTheLyingHalf();

        private static readonly Vector2[] Folded = FoldedHalf(inset: 0f);
        private static readonly Vector2[] FoldedInside = FoldedHalf(LightWidth);
        private static readonly Vector2[][] Facets = FacetsOf(FoldedInside);
        private static readonly Vector2[] FoldedHem = HemOfTheFoldedHalf();
        private static readonly Vector2[] FoldedShade = Shapes.ClipToConvex(Moved(Folded, new Vector2(0.05f, 0.1f)), Lying, Lying.Length);

        /// <summary>The cloth's turn along the fold: the light on it, and the crease behind that, each on the cloth's top and down its side.</summary>
        private static readonly Vector2[] Turn = BandAlongTheFold(0.0102f, -0.0316f);
        private static readonly Vector2[] TurnSide = BandDownTheSide(0.0102f, -0.0316f);
        private static readonly Vector2[] Crease = BandAlongTheFold(-0.0316f, -0.055f);
        private static readonly Vector2[] CreaseSide = BandDownTheSide(-0.0316f, -0.055f);

        private readonly Ink _ink;

        public HalfCoveredFigure(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.HalfCovered);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float cell = layout.width / (PieceLength + Past);
            if (!_ink.IsResolved || !(cell > 0f))
            {
                return;
            }

            var place = new Place(new Vector2(PieceLength / 2f * cell, layout.height - ((Edge + ClothSide) * cell)), cell);
            DrawPiece(context, place);
            DrawLyingHalf(context, place);
            DrawFoldedHalf(context, place);
            DrawTurn(context, place);
        }

        private void DrawPiece(MeshGenerationContext context, Place place)
        {
            Fill(context, place, Piece, new Vector2(0.05f, 0.19f), _ink.Shadow28);
            Fill(context, place, Piece, new Vector2(0f, PieceSide), _ink.SideOf(Swatch.Yellow));
            Fill(context, place, Piece, Vector2.zero, _ink.TopOf(Swatch.Yellow));
            Shapes.FillMark(context.painter2D, Palette.MarkOf(Swatch.Yellow), MarkScale * place.Cell, place.At(new Vector2(-0.5f, 0f)), _ink.Mark);
            DrawBevel(context, place, PieceBevel, BevelInk.Of(_ink, GroundFade.None));
            Fill(context, place, ShadeOnThePiece, Vector2.zero, _ink.Shadow22);
            Fill(context, place, ShadeOnItsSide, Vector2.zero, _ink.Shadow22);
        }

        private void DrawLyingHalf(MeshGenerationContext context, Place place)
        {
            Fill(context, place, Lying, new Vector2(0f, ClothSide), _ink.TarpSide);
            Fill(context, place, Lying, Vector2.zero, _ink.Tarp);
            DrawBevel(context, place, LyingBevel, BevelInk.OnCloth(_ink));
            DrawItsCrease(context.painter2D, place);
            StitchHem(context.painter2D, place, LyingHem);
            Fill(context, place, FoldedShade, Vector2.zero, _ink.Shadow24);
        }

        /// <summary>The bent crease over the piece's nose.</summary>
        private void DrawItsCrease(Painter2D painter, Place place)
        {
            painter.strokeColor = _ink.TarpFold;
            painter.lineWidth = CreaseWidth * place.Cell;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            painter.MoveTo(place.At(new Vector2(End - 0.33f, HemInset - Edge)));
            painter.QuadraticCurveTo(place.At(new Vector2(End - 0.2f, -0.05f)), place.At(new Vector2(End - 0.37f, Edge - HemInset)));
            painter.Stroke();
        }

        /// <summary>
        /// The half that is folded back: a light runs along its hem, round the facets, which lie on one of their colours so that
        /// no gap shows between them.
        /// </summary>
        private void DrawFoldedHalf(MeshGenerationContext context, Place place)
        {
            Fill(context, place, Folded, new Vector2(0f, FoldedSide), _ink.TarpSide);
            Fill(context, place, Folded, Vector2.zero, _ink.TarpEdge);
            Fill(context, place, FoldedInside, Vector2.zero, _ink.TarpFacet(1));
            for (int facet = 0; facet < Facets.Length; facet++)
            {
                Fill(context, place, Facets[facet], Vector2.zero, _ink.TarpFacet(facet));
            }

            StitchHem(context.painter2D, place, FoldedHem);
        }

        private void DrawTurn(MeshGenerationContext context, Place place)
        {
            Fill(context, place, Turn, Vector2.zero, _ink.TarpTurn);
            Fill(context, place, TurnSide, Vector2.zero, _ink.TarpFold);
            Fill(context, place, Crease, Vector2.zero, _ink.TarpCrease);
            Fill(context, place, CreaseSide, Vector2.zero, _ink.TarpCreaseSide);
        }

        /// <summary>
        /// Sews a hem along these points so that a stitch turns each of its corners ("hemline" in the drawing): every run between
        /// two of them has a whole number of stitches, with half a one at each of its ends.
        /// </summary>
        private void StitchHem(Painter2D painter, Place place, Vector2[] hem)
        {
            painter.strokeColor = _ink.TarpStitch;
            painter.lineWidth = Thread * place.Cell;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Miter;
            painter.BeginPath();
            painter.MoveTo(place.At(hem[0]));
            for (int corner = 1; corner < hem.Length; corner++)
            {
                Vector2 from = place.At(hem[corner - 1]);
                Vector2 to = place.At(hem[corner]);
                int stitches = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(hem[corner - 1], hem[corner]) / StitchPitch));
                float half = StitchShare / 2f / stitches;
                painter.LineTo(Vector2.Lerp(from, to, half));
                for (int stitch = 1; stitch < stitches; stitch++)
                {
                    float middle = (float)stitch / stitches;
                    painter.MoveTo(Vector2.Lerp(from, to, middle - half));
                    painter.LineTo(Vector2.Lerp(from, to, middle + half));
                }

                painter.MoveTo(Vector2.Lerp(from, to, 1f - half));
                painter.LineTo(to);
            }

            painter.Stroke();
        }

        private static void Fill(MeshGenerationContext context, Place place, Vector2[] shape, Vector2 moved, Color colour)
        {
            Vector2[] points = place.Of(shape);
            Shapes.FillPolygon(context, points, points.Length, moved * place.Cell, colour);
        }

        private static void DrawBevel(MeshGenerationContext context, Place place, Vector2[] outline, BevelInk ink)
        {
            Vector2[] points = place.Of(outline);
            Bevel.Draw(context, points, points.Length, Vector2.zero, ink, BevelWidth * place.Cell);
        }

        // ----- the shapes, in cells -----

        /// <summary>The point of the fold this far across the piece.</summary>
        private static Vector2 OnTheFold(float across) => new(FoldAtTheMiddle + (across * Lean), across);

        private static Vector2[] PieceTop(float inset)
        {
            var top = new Vector2[6];
            Shapes.Nose(top, PieceLength - (2f * inset), PieceBreadth - (2f * inset), Facing.East, PieceNose - ((1f - ClothDetails.HemCut) * inset));

            return top;
        }

        /// <summary>The shade that the fold throws on the piece's top, back along it.</summary>
        private static Vector2[] ShadeOfTheFold()
        {
            const float Reach = 0.1f;
            const float Half = PieceBreadth / 2f;

            return new[] { OnTheFold(-Half), OnTheFold(-Half) - new Vector2(Reach, 0f), OnTheFold(Half) - new Vector2(Reach, 0f), OnTheFold(Half) };
        }

        /// <summary>The same shade down the piece's side, where it narrows.</summary>
        private static Vector2[] ShadeDownTheSide()
        {
            const float Head = PieceBreadth / 2f;
            const float Foot = Head + PieceSide;

            return new[]
            {
                new Vector2(FoldFoot.x, Head), new Vector2(FoldFoot.x - 0.1f, Head), new Vector2(FoldFoot.x - 0.07f, Foot), new Vector2(FoldFoot.x, Foot),
            };
        }

        /// <summary>The outline of the cloth that still lies over the nose, this far in from its edges: from the fold's head round to its foot.</summary>
        private static Vector2[] LyingHalf(float inset)
        {
            float cut = ClothNose + (ClothDetails.HemCut * inset);
            float edge = Edge - inset;

            return new[]
            {
                OnTheFold(-edge), new Vector2(End - cut, -edge), new Vector2(End - inset, cut - Edge),
                new Vector2(End - inset, Edge - cut), new Vector2(End - cut, edge), OnTheFold(edge),
            };
        }

        /// <summary>The line that half's stitches follow. Its ends are under the folded half and under the turn, where none shows.</summary>
        private static Vector2[] HemOfTheLyingHalf()
        {
            var underTheFold = new Vector2(5f * StitchPitch, 0f);
            Vector2[] hem = LyingHalf(HemInset);
            hem[0] = hem[1] - underTheFold;
            hem[hem.Length - 1] = hem[hem.Length - 2] - underTheFold;

            return hem;
        }

        /// <summary>A point of the half that is folded back, bunched and turned over the fold.</summary>
        /// <param name="down">How far down the fold it is, as a share of the fold.</param>
        /// <param name="reach">How far out from the fold it is, as a share of the way to the straight hem.</param>
        private static Vector2 OnTheFoldedHalf(float down, float reach)
        {
            Vector2 fold = OnTheFold(Mathf.Lerp(-Edge, Edge, down));

            return Fold.Mirror(fold - new Vector2((End + fold.x) * Bunched * reach, 0f));
        }

        /// <summary>
        /// The outline of the half that is folded back, its hem drawn in by this much: from the fold's head along the hem to the
        /// fold's foot.
        /// </summary>
        private static Vector2[] FoldedHalf(float inset)
        {
            var outline = new Vector2[Kinks.Length + 2];
            outline[0] = FoldHead;
            for (int kink = 0; kink < Kinks.Length; kink++)
            {
                outline[kink + 1] = OnTheFoldedHalf(Kinks[kink].Down, Kinks[kink].Out - (inset / FoldedLength));
            }

            outline[outline.Length - 1] = FoldFoot;

            return outline;
        }

        /// <summary>The facets between the creases of the folded half with this outline.</summary>
        private static Vector2[][] FacetsOf(Vector2[] folded)
        {
            var facets = new Vector2[Creases.Length - 1][];
            for (int facet = 0; facet < facets.Length; facet++)
            {
                facets[facet] = new[]
                {
                    OnTheFoldedHalf(Creases[facet], reach: 0f), folded[facet + 1], folded[facet + 2], OnTheFoldedHalf(Creases[facet + 1], reach: 0f),
                };
            }

            return facets;
        }

        /// <summary>The line the folded half's stitches follow, from just off the fold round to just off it.</summary>
        private static Vector2[] HemOfTheFoldedHalf()
        {
            const float OffTheFold = 0.02f;
            const float Head = HemInset / (2f * Edge);
            var hem = new Vector2[Kinks.Length + 2];
            hem[0] = OnTheFoldedHalf(Head, OffTheFold);
            for (int kink = 0; kink < Kinks.Length; kink++)
            {
                hem[kink + 1] = OnTheFoldedHalf(Mathf.Clamp(Kinks[kink].Down, Head, 1f - Head), Kinks[kink].Out - (HemInset / FoldedLength));
            }

            hem[hem.Length - 1] = OnTheFoldedHalf(1f - Head, OffTheFold);

            return hem;
        }

        /// <summary>A band along the fold, between these two distances from it.</summary>
        private static Vector2[] BandAlongTheFold(float from, float to)
        {
            var near = new Vector2(from, 0f);
            var far = new Vector2(to, 0f);

            return new[] { FoldHead + near, FoldHead + far, FoldFoot + far, FoldFoot + near };
        }

        /// <summary>The same band down the cloth's side, from the fold's foot.</summary>
        private static Vector2[] BandDownTheSide(float from, float to)
        {
            Vector2 near = FoldFoot + new Vector2(from, 0f);
            Vector2 far = FoldFoot + new Vector2(to, 0f);
            var down = new Vector2(0f, ClothSide);

            return new[] { near, far, far + down, near + down };
        }

        private static Vector2[] Moved(Vector2[] shape, Vector2 by)
        {
            var moved = new Vector2[shape.Length];
            for (int point = 0; point < shape.Length; point++)
            {
                moved[point] = shape[point] + by;
            }

            return moved;
        }

        /// <summary>Where the cells lie in the figure.</summary>
        private readonly struct Place
        {
            private readonly Vector2 _middle;

            public Place(Vector2 middle, float cell)
            {
                _middle = middle;
                Cell = cell;
            }

            /// <summary>A cell's side, in units.</summary>
            public float Cell { get; }

            public Vector2 At(Vector2 point) => _middle + (point * Cell);

            public Vector2[] Of(Vector2[] shape)
            {
                var placed = new Vector2[shape.Length];
                for (int point = 0; point < shape.Length; point++)
                {
                    placed[point] = At(shape[point]);
                }

                return placed;
            }
        }
    }
}
