using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The design's soft shadows (CSS drop-shadow) as one mesh each, without an offscreen blur: the shape's convex outline,
    /// moved by the shadow's offset, is drawn in the shadow's colour from the blur's width inside its edge, where it is
    /// full, to the blur's width outside, where it is clear. A linear fall across twice the blur stands for the Gaussian
    /// fall of a CSS blur of that radius, which is half strength at the edge too.
    /// </summary>
    public static class SoftShadow
    {
        /// <summary>The most corners a shadow's outline may have.</summary>
        public const int MostCorners = 16;

        private static readonly Vector2[] Inner = new Vector2[MostCorners];
        private static readonly Vector2[] Outer = new Vector2[MostCorners];

        /// <summary>
        /// Draws the shadow of a convex outline (corners clockwise on the screen) moved by the offset, blurred by the radius,
        /// in the colour, whose alpha is the shadow's strength.
        /// </summary>
        public static void Draw(MeshGenerationContext context, Vector2[] corners, int count, Vector2 offset, float blur, Color colour)
        {
            if (count < 3 || count > MostCorners || colour.a <= 0f)
            {
                return;
            }

            Vector2 centre = Vector2.zero;
            for (int index = 0; index < count; index++)
            {
                centre += corners[index];
            }

            centre /= count;
            for (int index = 0; index < count; index++)
            {
                Vector2 previous = corners[(index + count - 1) % count];
                Vector2 here = corners[index];
                Vector2 next = corners[(index + 1) % count];
                Vector2 outward = Outward(previous, here, next, centre);
                float inset = Mathf.Min(blur, Vector2.Distance(here, centre) * 0.9f);
                Inner[index] = here + offset - (outward * inset);
                Outer[index] = here + offset + (outward * blur);
            }

            Color clear = colour;
            clear.a = 0f;
            MeshWriteData mesh = context.Allocate(1 + (2 * count), (3 * count) + (6 * count));
            mesh.SetNextVertex(Vertex(centre + offset, colour));
            for (int index = 0; index < count; index++)
            {
                mesh.SetNextVertex(Vertex(Inner[index], colour));
            }

            for (int index = 0; index < count; index++)
            {
                mesh.SetNextVertex(Vertex(Outer[index], clear));
            }

            for (int index = 0; index < count; index++)
            {
                ushort a = (ushort)(1 + index);
                ushort b = (ushort)(1 + ((index + 1) % count));
                mesh.SetNextIndex(0);
                mesh.SetNextIndex(a);
                mesh.SetNextIndex(b);
            }

            for (int index = 0; index < count; index++)
            {
                ushort innerA = (ushort)(1 + index);
                ushort innerB = (ushort)(1 + ((index + 1) % count));
                ushort outerA = (ushort)(1 + count + index);
                ushort outerB = (ushort)(1 + count + ((index + 1) % count));
                mesh.SetNextIndex(innerA);
                mesh.SetNextIndex(outerA);
                mesh.SetNextIndex(outerB);
                mesh.SetNextIndex(innerA);
                mesh.SetNextIndex(outerB);
                mesh.SetNextIndex(innerB);
            }
        }

        /// <summary>The corner's outward direction, scaled so that both of its edges move by one unit (a mitre).</summary>
        private static Vector2 Outward(Vector2 previous, Vector2 here, Vector2 next, Vector2 centre)
        {
            Vector2 normalIn = Normal(previous, here, centre);
            Vector2 normalOut = Normal(here, next, centre);
            Vector2 sum = normalIn + normalOut;
            float length = sum.magnitude;
            if (length < 0.0001f)
            {
                return normalIn;
            }

            Vector2 direction = sum / length;
            float cosine = Vector2.Dot(direction, normalIn);
            return direction / Mathf.Max(0.25f, cosine);
        }

        /// <summary>The unit normal of an edge that points away from the centre.</summary>
        private static Vector2 Normal(Vector2 a, Vector2 b, Vector2 centre)
        {
            Vector2 edge = b - a;
            var normal = new Vector2(edge.y, -edge.x);
            float length = normal.magnitude;
            if (length < 0.0001f)
            {
                return Vector2.zero;
            }

            normal /= length;
            return Vector2.Dot(normal, ((a + b) / 2f) - centre) < 0f ? -normal : normal;
        }

        private static Vertex Vertex(Vector2 position, Color colour) => new()
        {
            position = new Vector3(position.x, position.y, UnityEngine.UIElements.Vertex.nearZ),
            tint = colour,
        };
    }
}
