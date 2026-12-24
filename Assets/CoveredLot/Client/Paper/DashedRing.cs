using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The dashed ring on a ticket where a hole is still to come (docs/design-q198/pick/a.css, ".hole.o"): its dashes and gaps
    /// are evened so that a whole number of them goes round, as the browser draws a dashed round border.
    /// </summary>
    internal static class DashedRing
    {
        private const float Thickness = 2f;
        private const float Dash = 6f;
        private const float Gap = 4f;

        /// <summary>The sides a dash is drawn with.</summary>
        private const int DashSides = 4;

        /// <param name="painter">What is drawn with.</param>
        /// <param name="middle">The ring's middle.</param>
        /// <param name="radius">To the ring's outer edge.</param>
        /// <param name="colour">The dashes' colour.</param>
        public static void Draw(Painter2D painter, Vector2 middle, float radius, Color colour)
        {
            float line = radius - (Thickness / 2f);
            int dashes = Mathf.Max(1, Mathf.RoundToInt(2f * Mathf.PI * radius / (Dash + Gap)));
            float turn = 2f * Mathf.PI / dashes;
            float dash = turn * Dash / (Dash + Gap);
            painter.strokeColor = colour;
            painter.lineWidth = Thickness;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            for (int index = 0; index < dashes; index++)
            {
                float start = (index * turn) - (Mathf.PI / 2f);
                painter.MoveTo(Crescent.On(middle, line, start));
                for (int side = 1; side <= DashSides; side++)
                {
                    painter.LineTo(Crescent.On(middle, line, start + (dash * side / DashSides)));
                }
            }

            painter.Stroke();
        }
    }
}
