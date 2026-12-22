using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A day's hole on the ticket (docs/design-q198/pick/a.css, ".hole"): punched through the paper, with the paper's
    /// thickness and its shade along the top; a dashed ring where one is to come; or whole paper. The sheet gives its size.
    /// </summary>
    public sealed class HoleFigure : VisualElement
    {
        /// <summary>How far the paper's thickness shows at the hole's top, and how far its shade reaches.</summary>
        private const float RimDepth = 2f;
        private const float WallDepth = 4f;

        private const float RingThickness = 2f;
        private const float RingDash = 6f;
        private const float RingGap = 4f;

        /// <summary>The sides each half of a crescent's outline is drawn with: none strays more than a twentieth of a unit from a hole's arc.</summary>
        private const int ArcSides = 24;

        /// <summary>The sides a dash of the ring is drawn with.</summary>
        private const int DashSides = 4;

        private readonly Ink _ink;
        private readonly Vector2[] _crescent = new Vector2[2 * ArcSides];
        private DayHole _hole = DayHole.None;

        public HoleFigure(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.Hole);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Show(DayHole hole)
        {
            _hole = hole;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float radius = layout.width / 2f;
            if (!_ink.IsResolved || !(radius > 0f))
            {
                return;
            }

            switch (_hole)
            {
                case DayHole.None:
                    break;
                case DayHole.Ring:
                    DrawRing(context.painter2D, radius);
                    break;
                case DayHole.Punched:
                    DrawPunched(context, radius);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_hole), _hole, "A day's hole has three looks.");
            }
        }

        /// <summary>The ground through the hole, then the shade and over it the paper's thickness, each a crescent along the top.</summary>
        private void DrawPunched(MeshGenerationContext context, float radius)
        {
            var middle = new Vector2(radius, radius);
            Shapes.FillCircle(context.painter2D, middle, radius, _ink.Well);
            FillCrescent(context, middle, radius, WallDepth, _ink.HoleWall);
            FillCrescent(context, middle, radius, RimDepth, _ink.HoleRim);
        }

        /// <summary>
        /// Fills what the circle keeps clear of the same circle moved down by the depth: along the circle's own top from its
        /// left tip to its right, and back along the moved one's.
        /// </summary>
        private void FillCrescent(MeshGenerationContext context, Vector2 middle, float radius, float depth, Color colour)
        {
            // The two circles meet half the depth under the middle: this far below the level line on the one, above it on the other.
            float dip = Mathf.Asin(depth / (2f * radius));
            var moved = middle + new Vector2(0f, depth);
            for (int index = 0; index < ArcSides; index++)
            {
                float along = (float)index / ArcSides;
                _crescent[index] = On(middle, radius, Mathf.Lerp(Mathf.PI - dip, (2f * Mathf.PI) + dip, along));
                _crescent[ArcSides + index] = On(moved, radius, Mathf.Lerp((2f * Mathf.PI) - dip, Mathf.PI + dip, along));
            }

            Shapes.FillPolygon(context, _crescent, _crescent.Length, Vector2.zero, colour);
        }

        /// <summary>The ring: dashes and gaps evened so that a whole number of them goes round, as the browser draws a dashed round border.</summary>
        private void DrawRing(Painter2D painter, float radius)
        {
            var middle = new Vector2(radius, radius);
            float line = radius - (RingThickness / 2f);
            int dashes = Mathf.Max(1, Mathf.RoundToInt(2f * Mathf.PI * radius / (RingDash + RingGap)));
            float turn = 2f * Mathf.PI / dashes;
            float dash = turn * RingDash / (RingDash + RingGap);
            painter.strokeColor = _ink.TicketDash;
            painter.lineWidth = RingThickness;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            for (int index = 0; index < dashes; index++)
            {
                float start = (index * turn) - (Mathf.PI / 2f);
                painter.MoveTo(On(middle, line, start));
                for (int side = 1; side <= DashSides; side++)
                {
                    painter.LineTo(On(middle, line, start + (dash * side / DashSides)));
                }
            }

            painter.Stroke();
        }

        /// <summary>The point of the circle at this angle, in radians clockwise on the screen from its right.</summary>
        private static Vector2 On(Vector2 middle, float radius, float angle) =>
            middle + (radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
    }
}
