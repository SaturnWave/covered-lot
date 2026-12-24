using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>The hazard stripes round the foot of a pillar or of a post, half of each period dark; each leans 45 degrees and is cut at the band's ends.</summary>
    internal sealed class HazardStripes
    {
        private readonly Vector2[] _stripe = new Vector2[4];

        /// <param name="period">From one dark stripe to the next, across them.</param>
        public void Draw(Painter2D painter, Rect band, float period, Ink ink)
        {
            Shapes.FillRect(painter, band.x, band.y, band.width, band.height, ink.Hazard);

            // Turned 45 degrees, a period is this long across the band.
            float step = period * Mathf.Sqrt(2f);
            for (float from = band.xMin; from < band.xMax + band.height; from += step)
            {
                _stripe[0] = new Vector2(Mathf.Clamp(from, band.xMin, band.xMax), band.yMin);
                _stripe[1] = new Vector2(Mathf.Clamp(from + (step / 2f), band.xMin, band.xMax), band.yMin);
                _stripe[2] = new Vector2(Mathf.Clamp(from + (step / 2f) - band.height, band.xMin, band.xMax), band.yMax);
                _stripe[3] = new Vector2(Mathf.Clamp(from - band.height, band.xMin, band.xMax), band.yMax);
                painter.fillColor = ink.Mark;
                painter.BeginPath();
                Shapes.Polygon(painter, _stripe, _stripe.Length, Vector2.zero);
                painter.Fill();
            }
        }
    }
}
