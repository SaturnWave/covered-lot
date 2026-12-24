using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Credits
{
    /// <summary>
    /// One big tarp half off a lot (docs/design-q198/pick/settings.html, "halfOff"): the cloth still lies on the lot's left,
    /// hemmed, with lumps over the pieces under it; its other half is turned over a leaning fold and laid back on it, its
    /// underside up, in facets. The shapes are given in the lot's cells, from the upper left corner of its first cell.
    /// </summary>
    internal sealed class HalfOffTarp
    {
        /// <summary>How far in from the lot's edge the cloth ends, how much of its corners is cut, and how thick it is.</summary>
        private const float Inset = 0.12f;
        private const float Corner = 0.5f;
        private const float Side = 0.16f;

        /// <summary>How far the fold goes along for each cell it goes up: it leans by 7 degrees.</summary>
        private const float Lean = 0.12278f;

        /// <summary>The light along the cloth's edges, on the half that lies and on the one that is turned, and how thick the second is.</summary>
        private const float LightOnTheLying = 0.025f;
        private const float LightOnTheTurned = 0.03f;
        private const float TurnedSide = 0.05f;

        /// <summary>How far in from its edges the cloth is hemmed, and how far its hem runs on under the turned half, where it does not show.</summary>
        private const float HemInset = 0.13f;
        private const float UnderTheTurned = 0.3f;

        /// <summary>How far to the open half the fold throws its shade.</summary>
        private const float ShadeOnTheLot = 0.2f;

        /// <summary>A lump over a piece: how far in from its cells it ends, how much of its corners is cut, and how high it stands.</summary>
        private const float LumpInset = 0.15f;
        private const float LumpCorner = 0.14f;
        private const float LumpSide = 0.07f;

        /// <summary>A piece shows as a lump when it ends at least this far before the fold; one nearer to it lies under the turned half too.</summary>
        private const float ClearOfTheFold = 0.4f;

        /// <summary>The cloth's turn along the fold: the light on its crest, from a little before the fold, and the crease behind that.</summary>
        private const float TurnFrom = -0.015f;
        private const float TurnTo = 0.05f;
        private const float CreaseTo = 0.085f;

        private readonly Ink _ink;
        private readonly TurnedHem _hem;

        /// <summary>How far down the lot the cloth reaches; its left and its upper edge lie at <see cref="Inset"/>.</summary>
        private readonly float _foot;
        private readonly Vector2 _foldHead;
        private readonly Vector2 _foldFoot;
        private readonly ClothFold _fold;
        private readonly float _foldLength;

        private readonly Vector2[] _shadeOnTheLot;
        private readonly Vector2[] _lying;
        private readonly Vector2[] _lyingInside;
        private readonly Vector2[] _lyingHem;
        private readonly Vector2[][] _lumps;
        private readonly Vector2[][] _lumpSides;
        private readonly Vector2[] _shadeOnTheLying;
        private readonly Vector2[] _turned;
        private readonly Vector2[] _turnedInside;
        private readonly Vector2[][] _facets;
        private readonly Vector2[] _turnedHem;

        /// <param name="lot">The lot under it.</param>
        /// <param name="hem">Where it is turned back, and how far the turned half reaches.</param>
        public HalfOffTarp(Ink ink, PicturedLot lot, TurnedHem hem)
        {
            _ink = ink;
            _hem = hem;
            _foot = lot.Cells.Down - Inset;
            _foldHead = OnTheFold(Inset);
            _foldFoot = OnTheFold(_foot);
            _fold = new ClothFold(_foldHead, _foldFoot);
            _foldLength = Vector2.Distance(_foldHead, _foldFoot);

            _shadeOnTheLot = ShadeOfTheFold();
            _lying = LyingHalf(inset: 0f);
            _lyingInside = LyingHalf(LightOnTheLying);
            _lyingHem = HemOfTheLyingHalf();
            Vector2[][] lumps = lot.Pieces.Where(LiesClearOfTheFold).Select(LumpOver).ToArray();
            _lumps = lumps.Select(OnTheLyingHalf).ToArray();
            _lumpSides = lumps.Select(lump => OnTheLyingHalf(CellCloth.Moved(lump, new Vector2(0f, LumpSide)))).ToArray();

            _turned = TurnedHalf(light: 0f);
            _turnedInside = TurnedHalf(LightOnTheTurned);
            _facets = FacetsOf(_turnedInside);
            _turnedHem = HemOfTheTurnedHalf();
            _shadeOnTheLying = Shapes.ClipToConvex(CellCloth.Moved(_turned, new Vector2(-0.05f, 0.1f)), _lying, _lying.Length);
        }

        /// <param name="place">The upper left corner of the lot's first cell, and how large a cell is.</param>
        public void Draw(MeshGenerationContext context, CellPlace place)
        {
            DrawLyingHalf(context, place);
            DrawTurnedHalf(context, place);
            DrawFold(context, place);
        }

        private void DrawLyingHalf(MeshGenerationContext context, CellPlace place)
        {
            CellCloth.Fill(context, place, _shadeOnTheLot, Vector2.zero, _ink.Shadow30);
            CellCloth.Fill(context, place, _lying, new Vector2(0.05f, Side + 0.1f), _ink.Shadow40);
            CellCloth.Fill(context, place, _lying, new Vector2(0f, Side), _ink.TarpSide);
            CellCloth.Fill(context, place, _lying, Vector2.zero, _ink.TarpEdge);
            CellCloth.Fill(context, place, _lyingInside, Vector2.zero, _ink.Tarp);
            for (int lump = 0; lump < _lumps.Length; lump++)
            {
                CellCloth.Fill(context, place, _lumpSides[lump], Vector2.zero, _ink.LumpSide);
                CellCloth.Fill(context, place, _lumps[lump], Vector2.zero, _ink.LumpTop);
            }

            CellCloth.StitchHem(context.painter2D, _ink, place, _lyingHem, HemStitch.OverALot);
            CellCloth.Fill(context, place, _shadeOnTheLying, Vector2.zero, _ink.Shadow26);
        }

        /// <summary>The turned half: a light runs along its head and its hem, round the facets, which lie on one of their colours so that no gap shows between them.</summary>
        private void DrawTurnedHalf(MeshGenerationContext context, CellPlace place)
        {
            CellCloth.Fill(context, place, _turned, new Vector2(0f, TurnedSide), _ink.TarpSide);
            CellCloth.Fill(context, place, _turned, Vector2.zero, _ink.TarpEdge);
            CellCloth.Fill(context, place, _turnedInside, Vector2.zero, _ink.TarpFacet(1));
            for (int facet = 0; facet < _facets.Length; facet++)
            {
                CellCloth.Fill(context, place, _facets[facet], Vector2.zero, _ink.TarpFacet(facet));
            }

            CellCloth.StitchHem(context.painter2D, _ink, place, _turnedHem, HemStitch.OverALot);
        }

        /// <summary>The fold: light along its crest and dark where the cloth goes under, each on the cloth's top and down its front.</summary>
        private void DrawFold(MeshGenerationContext context, CellPlace place)
        {
            CellCloth.Fill(context, place, BandAlongTheFold(TurnFrom, TurnTo), Vector2.zero, _ink.TarpTurn);
            CellCloth.Fill(context, place, BandDownTheFront(TurnFrom, TurnTo), Vector2.zero, _ink.TarpFold);
            CellCloth.Fill(context, place, BandAlongTheFold(TurnTo, CreaseTo), Vector2.zero, _ink.TarpCrease);
            CellCloth.Fill(context, place, BandDownTheFront(TurnTo, CreaseTo), Vector2.zero, _ink.TarpCreaseSide);
        }

        // ----- the shapes, in cells -----

        /// <summary>The point of the fold at this height.</summary>
        private Vector2 OnTheFold(float y) => new(_hem.Fold + ((((Inset + _foot) / 2f) - y) * Lean), y);

        /// <summary>The shade the fold throws on the open half of the lot, down to the foot of the cloth's front.</summary>
        private Vector2[] ShadeOfTheFold()
        {
            var across = new Vector2(ShadeOnTheLot, 0f);
            var down = new Vector2(0f, Side);

            return new[] { _foldHead, _foldHead + across, _foldFoot + across + down, _foldFoot + down };
        }

        /// <summary>The outline of the half that lies, this far in from the cloth's edges: from the left end of its head round to its left side.</summary>
        private Vector2[] LyingHalf(float inset)
        {
            float cut = Corner + (ClothDetails.HemCut * inset);
            float left = Inset + inset;
            float head = Inset + inset;
            float foot = _foot - inset;

            return new[]
            {
                new Vector2(Inset + cut, head), OnTheFold(head), OnTheFold(foot), new Vector2(Inset + cut, foot),
                new Vector2(left, _foot - cut), new Vector2(left, Inset + cut),
            };
        }

        /// <summary>The line that half's stitches follow, from under the turned half round to under it again.</summary>
        private Vector2[] HemOfTheLyingHalf()
        {
            Vector2[] outline = LyingHalf(HemInset);
            var underTheTurned = new Vector2(UnderTheTurned, 0f);

            return new[] { outline[1] - underTheTurned, outline[0], outline[5], outline[4], outline[3], outline[2] - underTheTurned };
        }

        private bool LiesClearOfTheFold(PicturedPiece piece) => piece.Column + piece.Cells.Across <= _hem.Fold - ClearOfTheFold;

        private static Vector2[] LumpOver(PicturedPiece piece)
        {
            var lump = new Vector2[8];
            float across = piece.Cells.Across - (2f * LumpInset);
            float down = piece.Cells.Down - (2f * LumpInset);
            Shapes.Octagon(lump, piece.Column + LumpInset, piece.Row + LumpInset, across, down, LumpCorner);

            return lump;
        }

        /// <summary>What of a shape lies on the half that lies, inside the light along its edges.</summary>
        private Vector2[] OnTheLyingHalf(Vector2[] shape) => Shapes.ClipToConvex(shape, _lyingInside, _lyingInside.Length);

        /// <summary>A point of the turned half: this share of the way down the fold, and this far back from it. The cloth's own edges ran level, so turned over the leaning fold they rise.</summary>
        private Vector2 OnTheTurnedHalf(float down, float back) => _fold.Mirror(Vector2.Lerp(_foldHead, _foldFoot, down) + new Vector2(back, 0f));

        /// <summary>The outline of the turned half inside a light this wide along its head and its hem: from the fold's head along the hem to its foot.</summary>
        private Vector2[] TurnedHalf(float light)
        {
            IReadOnlyList<(float Down, float Back)> kinks = _hem.Kinks;
            float head = light / _foldLength;
            var outline = new Vector2[kinks.Count + 2];
            outline[0] = OnTheTurnedHalf(head, back: 0f);
            for (int kink = 0; kink < kinks.Count; kink++)
            {
                outline[kink + 1] = OnTheTurnedHalf(Mathf.Max(head, kinks[kink].Down), kinks[kink].Back - light);
            }

            outline[outline.Length - 1] = _foldFoot;

            return outline;
        }

        /// <summary>The facets of the turned half with this outline: one between each two kinks of its hem, up to the fold.</summary>
        private Vector2[][] FacetsOf(Vector2[] turned)
        {
            IReadOnlyList<(float Down, float Back)> kinks = _hem.Kinks;
            var facets = new Vector2[kinks.Count - 1][];
            for (int facet = 0; facet < facets.Length; facet++)
            {
                Vector2 above = facet == 0 ? turned[0] : OnTheTurnedHalf(kinks[facet].Down, back: 0f);
                facets[facet] = new[] { above, turned[facet + 1], turned[facet + 2], OnTheTurnedHalf(kinks[facet + 1].Down, back: 0f) };
            }

            return facets;
        }

        /// <summary>The line the turned half's stitches follow, from the fold round to the fold.</summary>
        private Vector2[] HemOfTheTurnedHalf()
        {
            IReadOnlyList<(float Down, float Back)> kinks = _hem.Kinks;
            float head = HemInset / _foldLength;
            var hem = new Vector2[kinks.Count + 2];
            hem[0] = OnTheTurnedHalf(head, back: 0f);
            for (int kink = 0; kink < kinks.Count; kink++)
            {
                hem[kink + 1] = OnTheTurnedHalf(Mathf.Clamp(kinks[kink].Down, head, 1f - head), kinks[kink].Back - HemInset);
            }

            hem[hem.Length - 1] = OnTheTurnedHalf(1f - head, back: 0f);

            return hem;
        }

        /// <summary>A band along the fold, between these two distances from it to the open half: its head, then its foot.</summary>
        private Vector2[] BandAlongTheFold(float from, float to)
        {
            var near = new Vector2(from, 0f);
            var far = new Vector2(to, 0f);

            return new[] { _foldHead + near, _foldHead + far, _foldFoot + far, _foldFoot + near };
        }

        /// <summary>The same band down the cloth's front, from the fold's foot.</summary>
        private Vector2[] BandDownTheFront(float from, float to)
        {
            Vector2 near = _foldFoot + new Vector2(from, 0f);
            Vector2 far = _foldFoot + new Vector2(to, 0f);
            var down = new Vector2(0f, Side);

            return new[] { near, far, far + down, near + down };
        }
    }
}
