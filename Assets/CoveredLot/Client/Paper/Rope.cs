using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>The curve a strand of rope hangs in: its two ends, and the two points that pull it, as a cubic Bezier curve has them.</summary>
    internal readonly struct Strand
    {
        public Strand(Vector2 start, Vector2 startPull, Vector2 endPull, Vector2 end)
        {
            Start = start;
            StartPull = startPull;
            EndPull = endPull;
            End = end;
        }

        public Vector2 Start { get; }

        public Vector2 StartPull { get; }

        public Vector2 EndPull { get; }

        public Vector2 End { get; }

        /// <summary>The point this share of the way along the curve's own measure, from 0 to 1.</summary>
        public Vector2 At(float t)
        {
            float left = 1f - t;
            return (left * left * left * Start) + (3f * left * left * t * StartPull) + (3f * left * t * t * EndPull) + (t * t * t * End);
        }
    }

    /// <summary>
    /// Tarp rope (docs/design-q198/pick/league.html, "rope"): a strand with a dark line along both sides and the turns of its
    /// twist across it.
    /// </summary>
    internal sealed class Rope
    {
        private const float LineWidth = 10f;
        private const float FaceWidth = 7f;
        private const float ShadowWidth = 9f;

        /// <summary>A turn of the twist along the strand, and the space to the next.</summary>
        private const float Turn = 1.6f;
        private const float BetweenTurns = 5f;

        /// <summary>The points a strand is measured at: none of the straight steps between them strays a tenth of a unit from its curve.</summary>
        private const int Steps = 24;

        private readonly float _unit;
        private readonly Vector2[] _points = new Vector2[Steps + 1];

        /// <param name="unit">The size of a unit of the design's drawing, in the panel's units.</param>
        public Rope(float unit) => _unit = unit;

        /// <summary>Draws the strand: its lines, its face, and the turns across it.</summary>
        public void Draw(Painter2D painter, Strand strand, Color line, Color face, Color turns)
        {
            Stroke(painter, strand, LineWidth, line);
            Stroke(painter, strand, FaceWidth, face);
            StrokeTurns(painter, strand, turns);
        }

        /// <summary>Draws the shade the strand throws on what is right behind it.</summary>
        public void DrawShadow(Painter2D painter, Strand strand, Color shade) => Stroke(painter, strand, ShadowWidth, shade);

        private void Stroke(Painter2D painter, Strand strand, float width, Color colour)
        {
            painter.strokeColor = colour;
            painter.lineWidth = width * _unit;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(strand.Start);
            painter.BezierCurveTo(strand.StartPull, strand.EndPull, strand.End);
            painter.Stroke();
        }

        private void StrokeTurns(Painter2D painter, Strand strand, Color colour)
        {
            for (int step = 0; step <= Steps; step++)
            {
                _points[step] = strand.At((float)step / Steps);
            }

            painter.strokeColor = colour;
            painter.lineWidth = FaceWidth * _unit;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
            float pitch = (Turn + BetweenTurns) * _unit;
            float next = 0f;
            float passed = 0f;
            for (int step = 0; step < Steps; step++)
            {
                Vector2 from = _points[step];
                Vector2 to = _points[step + 1];
                float length = Vector2.Distance(from, to);
                while (length > 0f && next < passed + length)
                {
                    Vector2 along = (to - from) / length;
                    Vector2 turn = from + (along * (next - passed));
                    painter.MoveTo(turn);
                    painter.LineTo(turn + (along * (Turn * _unit)));
                    next += pitch;
                }

                passed += length;
            }

            painter.Stroke();
        }
    }
}
