using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Fail
{
    /// <summary>RETRY's turning arrow, cut out of a thick plate (docs/design-q198/pick/fail.html, "arrow"): a ring with its gap at the upper left, and a solid head.</summary>
    internal sealed class RetryArrowFigure : VisualElement
    {
        private const float Radius = 21.5f;
        private const float Band = 10.5f;

        /// <summary>How far the head's base reaches to each side of the ring's middle line, and how long the head is.</summary>
        private const float HeadReach = 13.5f;
        private const float HeadLength = 20f;

        /// <summary>How thick the plate is, seen under the arrow.</summary>
        private const int Thickness = 6;

        /// <summary>The ring runs anticlockwise from its square end to its head, in degrees clockwise from the right.</summary>
        private const float FromDegrees = 170f;
        private const float ToDegrees = -106f;

        /// <summary>How far the ring runs on into the head, so that no seam shows between the two.</summary>
        private const float IntoTheHead = 1f / Radius;

        private const int Steps = 48;

        private static readonly Vector2 DrawnSize = new(62f, 70f);
        private static readonly Vector2 DrawnMiddle = new(32.5f, 36f);

        private readonly Ink _ink;
        private readonly float _scale;
        private readonly Vector2[] _ring = new Vector2[Steps + 1];
        private readonly Vector2[] _head = new Vector2[3];
        private readonly Vector2[] _headSide = new Vector2[5];

        /// <param name="scale">How many times its drawn size it has.</param>
        public RetryArrowFigure(Ink ink, float scale)
        {
            _ink = ink;
            _scale = scale;
            pickingMode = PickingMode.Ignore;
            style.width = DrawnSize.x * scale;
            style.height = DrawnSize.y * scale;
            style.flexShrink = 0f;
            Outline();
            generateVisualContent += Draw;
        }

        private void Outline()
        {
            float from = FromDegrees * Mathf.Deg2Rad;
            float to = ToDegrees * Mathf.Deg2Rad;
            for (int step = 0; step <= Steps; step++)
            {
                _ring[step] = At(Mathf.Lerp(from, to - IntoTheHead, step / (float)Steps)) * (Radius * _scale);
            }

            Vector2 outward = At(to);
            Vector2 onward = new(outward.y, -outward.x);
            Vector2 neck = outward * Radius;
            _head[0] = (neck + (outward * HeadReach)) * _scale;
            _head[1] = (neck + (onward * HeadLength)) * _scale;
            _head[2] = (neck - (outward * HeadReach)) * _scale;
            var down = new Vector2(0f, Thickness * _scale);
            _headSide[0] = _head[0];
            _headSide[1] = _head[2];
            _headSide[2] = _head[2] + down;
            _headSide[3] = _head[1] + down;
            _headSide[4] = _head[1];
        }

        private static Vector2 At(float radians) => new(Mathf.Cos(radians), Mathf.Sin(radians));

        private void Draw(MeshGenerationContext context)
        {
            if (!_ink.IsResolved)
            {
                return;
            }

            Vector2 middle = DrawnMiddle * _scale;
            DrawArrow(context, middle + (new Vector2(3f, 9f) * _scale), _ink.Shadow18);
            for (int down = Thickness; down > 0; down--)
            {
                DrawRing(context.painter2D, middle + new Vector2(0f, down * _scale), _ink.AccentBase);
            }

            Shapes.FillPolygon(context, _headSide, _headSide.Length, middle, _ink.AccentBase);
            DrawArrow(context, middle, _ink.White);
        }

        private void DrawArrow(MeshGenerationContext context, Vector2 middle, Color colour)
        {
            DrawRing(context.painter2D, middle, colour);
            Shapes.FillPolygon(context, _head, _head.Length, middle, colour);
        }

        private void DrawRing(Painter2D painter, Vector2 middle, Color colour)
        {
            painter.strokeColor = colour;
            painter.lineWidth = Band * _scale;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Miter;
            painter.BeginPath();
            painter.MoveTo(middle + _ring[0]);
            for (int step = 1; step < _ring.Length; step++)
            {
                painter.LineTo(middle + _ring[step]);
            }

            painter.Stroke();
        }
    }
}
