using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>An eyelet in a ticket's paper with the dark behind it, from which something hangs by a rope (docs/design-q198/pick/league.html, "hang").</summary>
    internal static class PaperEyelet
    {
        /// <summary>The ring, how thick it lies on the paper, its inner edge, and the hole in it, which begins a little lower.</summary>
        private const float RingRadius = 19f;
        private const float RingDepth = 1.6f;
        private const float EdgeRadius = 12f;
        private const float HoleRadius = 11.4f;
        private const float HoleLower = 2f;

        /// <param name="unit">The size of a unit of the design's drawing, in the panel's units.</param>
        public static void Draw(Painter2D painter, Ink ink, Vector2 middle, float unit)
        {
            Shapes.FillCircle(painter, middle + new Vector2(0f, RingDepth * unit), RingRadius * unit, ink.TarpSide);
            Shapes.FillCircle(painter, middle, RingRadius * unit, ink.HoleRing);
            Shapes.FillCircle(painter, middle, EdgeRadius * unit, ink.TarpSide);
            Shapes.FillCircle(painter, middle + new Vector2(0f, HoleLower * unit), HoleRadius * unit, ink.HoleDark);
        }
    }
}
