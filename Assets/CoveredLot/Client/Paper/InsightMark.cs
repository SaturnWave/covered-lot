using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The mark that a cover lifted by Insight carries on the lot, large (docs/design-q198/pick/insight.html, "eyeMark"): an eye on
    /// a dark plate with cut corners, which stands for a charge of Insight.
    /// </summary>
    internal sealed class InsightMark : VisualElement
    {
        /// <summary>The width the design draws the mark in, which its other measures are for.</summary>
        private const float DrawnWidth = 48f;
        private const float Cut = 6f;
        private const float HalfTheEye = 17.28f;
        private const float LidsReach = 15.9f;
        private const float LidsWidth = 3.6f;
        private const float Pupil = 4.6f;

        private readonly Ink _ink;
        private readonly Vector2[] _plate = new Vector2[8];

        public InsightMark(Ink ink)
        {
            _ink = ink;
            AddToClassList(StyleNames.InsightMark);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        /// <summary>The eye's outline is left open where it began, as the mark's on the lot is (<see cref="Stage.PieceFigure"/>).</summary>
        private void Draw(MeshGenerationContext context)
        {
            float unit = layout.width / DrawnWidth;
            if (!_ink.IsResolved || !(unit > 0f))
            {
                return;
            }

            Shapes.Octagon(_plate, 0f, 0f, layout.width, layout.height, Cut * unit);
            Shapes.FillPolygon(context, _plate, _plate.Length, Vector2.zero, _ink.Mark);
            Vector2 middle = layout.size / 2f;
            var corner = new Vector2(HalfTheEye * unit, 0f);
            var lid = new Vector2(0f, LidsReach * unit);
            Painter2D painter = context.painter2D;
            painter.strokeColor = _ink.Cream;
            painter.lineWidth = LidsWidth * unit;
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(middle - corner);
            painter.QuadraticCurveTo(middle - lid, middle + corner);
            painter.QuadraticCurveTo(middle + lid, middle - corner);
            painter.Stroke();
            painter.lineCap = LineCap.Butt;
            Shapes.FillCircle(painter, middle, Pupil * unit, _ink.Cream);
        }
    }
}
