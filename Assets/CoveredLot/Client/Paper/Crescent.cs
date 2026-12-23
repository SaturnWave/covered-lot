using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// What a round hole shows of the thickness it is punched through: the part of its circle that the same circle moved down
    /// keeps clear, a crescent along the hole's top.
    /// </summary>
    internal sealed class Crescent
    {
        /// <summary>The sides each half of the outline is drawn with: none strays more than a twentieth of a unit from a hole's arc.</summary>
        private const int ArcSides = 24;

        private readonly Vector2[] _outline = new Vector2[2 * ArcSides];

        /// <summary>Fills the crescent, along the circle's own top from its left tip to its right, and back along the moved one's.</summary>
        public void Fill(MeshGenerationContext context, Vector2 middle, float radius, float depth, Color colour)
        {
            // The two circles meet half the depth under the middle: this far below the level line on the one, above it on the other.
            float dip = Mathf.Asin(depth / (2f * radius));
            Vector2 moved = middle + new Vector2(0f, depth);
            for (int index = 0; index < ArcSides; index++)
            {
                float along = (float)index / ArcSides;
                _outline[index] = On(middle, radius, Mathf.Lerp(Mathf.PI - dip, (2f * Mathf.PI) + dip, along));
                _outline[ArcSides + index] = On(moved, radius, Mathf.Lerp((2f * Mathf.PI) - dip, Mathf.PI + dip, along));
            }

            Shapes.FillPolygon(context, _outline, _outline.Length, Vector2.zero, colour);
        }

        /// <summary>The point of the circle at this angle, in radians clockwise on the screen from its right.</summary>
        public static Vector2 On(Vector2 middle, float radius, float angle) =>
            middle + (radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
    }
}
