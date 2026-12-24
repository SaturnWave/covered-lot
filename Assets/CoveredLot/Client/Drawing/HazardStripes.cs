using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>The hazard stripes round the foot of a pillar or of a post, half of each period dark; each leans 45 degrees and is cut at the band's ends.</summary>
    internal sealed class HazardStripes
    {
        /// <summary>Round the part of a stripe that lies on the band: the ends of its two sides, and a corner of the band between them where it has one.</summary>
        private readonly Vector2[] _stripe = new Vector2[6];

        /// <param name="period">From one dark stripe to the next, across them.</param>
        public void Draw(Painter2D painter, Rect band, float period, Ink ink)
        {
            Shapes.FillRect(painter, band.x, band.y, band.width, band.height, ink.Hazard);

            // Turned 45 degrees, a period is this long across the band.
            float step = period * Mathf.Sqrt(2f);
            float end = band.width + band.height;
            painter.fillColor = ink.Mark;
            for (float from = 0f; from < end; from += step)
            {
                painter.BeginPath();
                Shapes.Polygon(painter, _stripe, Cut(band, from, Mathf.Min(from + (step / 2f), end)), Vector2.zero);
                painter.Fill();
            }
        }

        /// <summary>
        /// Works out what lies on the band of the stripe between two leaning lines, each given by where it meets the band's upper
        /// edge, drawn on to the right, from the band's left end. Returns how many corners that has.
        /// </summary>
        private int Cut(Rect band, float from, float to)
        {
            int corners = 0;
            _stripe[corners++] = UpperEnd(band, from);
            if (from < band.width && to > band.width)
            {
                _stripe[corners++] = new Vector2(band.xMax, band.yMin);
            }

            _stripe[corners++] = UpperEnd(band, to);
            _stripe[corners++] = LowerEnd(band, to);
            if (from < band.height && to > band.height)
            {
                _stripe[corners++] = new Vector2(band.xMin, band.yMax);
            }

            _stripe[corners++] = LowerEnd(band, from);

            return corners;
        }

        /// <summary>Where a line comes onto the band: at its upper edge or, further on, at its right end.</summary>
        private static Vector2 UpperEnd(Rect band, float line)
        {
            float across = Mathf.Min(line, band.width);

            return new Vector2(band.xMin + across, band.yMin + line - across);
        }

        /// <summary>Where it leaves the band: at its left end or, further on, at its lower edge.</summary>
        private static Vector2 LowerEnd(Rect band, float line)
        {
            float down = Mathf.Min(line, band.height);

            return new Vector2(band.xMin + line - down, band.yMin + down);
        }
    }
}
