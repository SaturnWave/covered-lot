using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// Draws a big tarp whose lower right corner is turned back over it (docs/design-q198/pick/b.js, "tarp"): the cloth with
    /// its stitched hem and an eyelet at each of the other corners, and the turned corner, the cloth's underside up, along
    /// its fold. Its lines, its thickness and its eyelets are given in a unit that grows with the drawing.
    /// </summary>
    internal sealed class TurnedTarp
    {
        private const float Thickness = 9f;

        /// <summary>How far in from the cloth's edge its hem lies.</summary>
        private const float HemInset = 9f;

        /// <summary>How much farther than the cloth's corners the hem's are cut, as a share of the inset.</summary>
        private const float HemCut = 0.42f;

        private readonly Ink _ink;
        private readonly Vector2[] _cloth = new Vector2[8];
        private readonly Vector2[] _hem = new Vector2[8];
        private readonly Vector2[] _corner = new Vector2[4];
        private readonly Vector2[] _cornerHem = new Vector2[4];

        public TurnedTarp(Ink ink) => _ink = ink;

        /// <summary>How far under the cloth's top its side reaches.</summary>
        /// <param name="unit">The size of the drawing's unit.</param>
        public static float DepthAt(float unit) => Thickness * unit;

        /// <param name="place">Where the cloth's top lies.</param>
        /// <param name="unit">The size of the drawing's unit.</param>
        /// <param name="cut">How far the cloth's corners are cut.</param>
        /// <param name="turned">How far along the cloth's foot, and up its right side, the turned corner reaches.</param>
        /// <remarks>Every call names the unit and the cut, as two sizes side by side would swap unseen.</remarks>
        public void Draw(MeshGenerationContext context, Rect place, float unit, float cut, Vector2 turned)
        {
            var foldRight = new Vector2(place.xMax, place.yMax - turned.y);
            var foldFoot = new Vector2(place.xMax - turned.x, place.yMax);
            float inset = HemInset * unit;
            float hemCut = cut + (HemCut * inset);

            // Where the hem meets the fold, coming down the right side and along the foot.
            var hemRight = new Vector2(place.xMax - inset, foldRight.y + (turned.y * inset / turned.x));
            var hemFoot = new Vector2(foldFoot.x + (turned.x * inset / turned.y), place.yMax - inset);

            SetCloth(place, cut, foldRight, foldFoot);
            SetHem(place, inset, hemCut, hemRight, hemFoot);
            BevelInk bevel = BevelInk.Of(_ink, GroundFade.None);
            Shapes.FillPolygon(context, _cloth, _cloth.Length, new Vector2(4f, Thickness + 6f) * unit, _ink.Shadow42);
            Shapes.FillPolygon(context, _cloth, _cloth.Length, new Vector2(0f, Thickness) * unit, _ink.TarpSide);
            Shapes.FillPolygon(context, _cloth, _cloth.Length, Vector2.zero, _ink.Tarp);
            Stitch(context.painter2D, _hem, unit);
            Bevel.Draw(context, _cloth, _cloth.Length, Vector2.zero, bevel, 2f * unit);

            float eyeletAcross = cut + (4f * unit);
            float eyeletDown = inset + (12f * unit);
            DrawEyelet(context.painter2D, new Vector2(place.xMin + eyeletAcross, place.yMin + eyeletDown), unit);
            DrawEyelet(context.painter2D, new Vector2(place.xMax - eyeletAcross, place.yMin + eyeletDown), unit);
            DrawEyelet(context.painter2D, new Vector2(place.xMin + eyeletAcross, place.yMax - eyeletDown), unit);

            var fold = new Fold(foldRight, foldFoot);
            _corner[0] = foldFoot;
            _corner[1] = fold.Mirror(new Vector2(place.xMax - cut, place.yMax));
            _corner[2] = fold.Mirror(new Vector2(place.xMax, place.yMax - cut));
            _corner[3] = foldRight;
            _cornerHem[0] = hemFoot;
            _cornerHem[1] = fold.Mirror(new Vector2(place.xMax - hemCut, place.yMax - inset));
            _cornerHem[2] = fold.Mirror(new Vector2(place.xMax - inset, place.yMax - hemCut));
            _cornerHem[3] = hemRight;
            Shapes.FillPolygon(context, _corner, _corner.Length, new Vector2(-1f, 6f) * unit, _ink.Shadow26);
            Shapes.FillPolygon(context, _corner, _corner.Length, new Vector2(0f, 3f) * unit, _ink.TarpSide);
            Shapes.FillPolygon(context, _corner, _corner.Length, Vector2.zero, _ink.TarpUnder);
            Stitch(context.painter2D, _cornerHem, unit);
            Bevel.Draw(context, _corner, _corner.Length, Vector2.zero, bevel, 1.8f * unit);
            DrawFold(context.painter2D, foldRight, foldFoot, 2.2f * unit);
        }

        /// <summary>The cloth's outline, clockwise from its upper left corner, its lower right one cut off along the fold.</summary>
        private void SetCloth(Rect place, float cut, Vector2 foldRight, Vector2 foldFoot)
        {
            _cloth[0] = new Vector2(place.xMin + cut, place.yMin);
            _cloth[1] = new Vector2(place.xMax - cut, place.yMin);
            _cloth[2] = new Vector2(place.xMax, place.yMin + cut);
            _cloth[3] = foldRight;
            _cloth[4] = foldFoot;
            _cloth[5] = new Vector2(place.xMin + cut, place.yMax);
            _cloth[6] = new Vector2(place.xMin, place.yMax - cut);
            _cloth[7] = new Vector2(place.xMin, place.yMin + cut);
        }

        /// <summary>The hem from the fold's foot round to its right end.</summary>
        private void SetHem(Rect place, float inset, float cut, Vector2 hemRight, Vector2 hemFoot)
        {
            _hem[0] = hemFoot;
            _hem[1] = new Vector2(place.xMin + cut, place.yMax - inset);
            _hem[2] = new Vector2(place.xMin + inset, place.yMax - cut);
            _hem[3] = new Vector2(place.xMin + inset, place.yMin + cut);
            _hem[4] = new Vector2(place.xMin + cut, place.yMin + inset);
            _hem[5] = new Vector2(place.xMax - cut, place.yMin + inset);
            _hem[6] = new Vector2(place.xMax - inset, place.yMin + cut);
            _hem[7] = hemRight;
        }

        private void Stitch(Painter2D painter, Vector2[] hem, float unit)
        {
            painter.strokeColor = _ink.TarpStitch;
            painter.lineWidth = 1.5f * unit;
            painter.lineCap = LineCap.Butt;
            Shapes.StrokeDashedRun(painter, hem, hem.Length, 5f * unit, 4f * unit);
        }

        private void DrawEyelet(Painter2D painter, Vector2 middle, float unit)
        {
            Shapes.FillCircle(painter, middle + new Vector2(0f, unit), 5.2f * unit, _ink.TarpSide);
            Shapes.FillCircle(painter, middle, 5f * unit, _ink.EyeletRim);
            Shapes.FillCircle(painter, middle, 2.5f * unit, _ink.EyeletHole);
        }

        private void DrawFold(Painter2D painter, Vector2 from, Vector2 to, float width)
        {
            painter.strokeColor = _ink.TarpTurn;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }

        /// <summary>The line the corner is turned over.</summary>
        private readonly struct Fold
        {
            private readonly Vector2 _from;
            private readonly Vector2 _along;

            public Fold(Vector2 from, Vector2 to)
            {
                _from = from;
                _along = (to - from).normalized;
            }

            /// <summary>Where a point of the corner lies once it is turned.</summary>
            public Vector2 Mirror(Vector2 point) => (2f * (_from + (Vector2.Dot(point - _from, _along) * _along))) - point;
        }
    }
}
