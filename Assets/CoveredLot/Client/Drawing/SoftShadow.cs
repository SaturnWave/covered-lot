using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The design's soft shadows (CSS filter: drop-shadow) as one mesh each, without an offscreen blur. A drop-shadow blurs
    /// the element's shape with a Gaussian whose standard deviation is the shadow's blur length, as Chrome draws it (a
    /// box-shadow's blur is twice its deviation; a drop-shadow's is the deviation itself, so it reaches about twice as far).
    /// The plates that cast one are rectangles whose small chamfers the blur all but hides, so the shadow is the blurred
    /// rectangle: its strength at a point is the product of the two axes' falls, each the share of a Gaussian that lies
    /// across the rectangle's span on that axis. The mesh is a grid whose lines stand half a deviation apart through each
    /// edge's fall, out to three deviations, where the shadow is gone; between its points the strength runs straight,
    /// within a hundredth of the Gaussian's.
    /// </summary>
    public static class SoftShadow
    {
        /// <summary>How far the fall is followed each side of an edge, in deviations: three, beyond which a Gaussian leaves less than 0.2%.</summary>
        private const float Reach = 3f;

        /// <summary>The grid's step through a fall, in deviations.</summary>
        private const float Step = 0.5f;

        /// <summary>The grid lines through one edge's fall: from three deviations outside to three inside.</summary>
        private const int LinesPerEdge = (int)(2f * Reach / Step) + 1;

        private static readonly float[] Xs = new float[2 * LinesPerEdge];
        private static readonly float[] Ys = new float[2 * LinesPerEdge];
        private static readonly float[] Across = new float[2 * LinesPerEdge];
        private static readonly float[] Down = new float[2 * LinesPerEdge];

        /// <summary>
        /// Draws the shadow of the rectangle moved by the offset and blurred by the deviation, in the colour, whose alpha is
        /// the shadow's strength.
        /// </summary>
        public static void Draw(MeshGenerationContext context, Rect shape, Vector2 offset, float deviation, Color colour)
        {
            if (colour.a <= 0f || deviation <= 0f || shape.width <= 0f || shape.height <= 0f)
            {
                return;
            }

            float left = shape.xMin + offset.x;
            float right = shape.xMax + offset.x;
            float top = shape.yMin + offset.y;
            float bottom = shape.yMax + offset.y;
            int columns = Lines(Xs, left, right, deviation);
            int rows = Lines(Ys, top, bottom, deviation);
            for (int column = 0; column < columns; column++)
            {
                Across[column] = ShareBetween(Xs[column], left, right, deviation);
            }

            for (int row = 0; row < rows; row++)
            {
                Down[row] = ShareBetween(Ys[row], top, bottom, deviation);
            }

            MeshWriteData mesh = context.Allocate(columns * rows, (columns - 1) * (rows - 1) * 6);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    Color tint = colour;
                    tint.a = colour.a * Across[column] * Down[row];
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(Xs[column], Ys[row], Vertex.nearZ),
                        tint = tint,
                    });
                }
            }

            for (int row = 0; row < rows - 1; row++)
            {
                for (int column = 0; column < columns - 1; column++)
                {
                    ushort topLeft = (ushort)((row * columns) + column);
                    ushort topRight = (ushort)(topLeft + 1);
                    ushort bottomLeft = (ushort)(topLeft + columns);
                    ushort bottomRight = (ushort)(bottomLeft + 1);
                    mesh.SetNextIndex(topLeft);
                    mesh.SetNextIndex(topRight);
                    mesh.SetNextIndex(bottomRight);
                    mesh.SetNextIndex(topLeft);
                    mesh.SetNextIndex(bottomRight);
                    mesh.SetNextIndex(bottomLeft);
                }
            }
        }

        /// <summary>
        /// The grid lines on one axis, in order: through each edge's fall, half a deviation apart, from three deviations
        /// outside to three inside. Where the two falls overlap (a span under six deviations), the far edge's lines go on
        /// from where the near edge's stop.
        /// </summary>
        private static int Lines(float[] into, float from, float to, float deviation)
        {
            int count = Fall(into, 0, from, to, deviation);
            return Fall(into, count, to, to, deviation);
        }

        /// <summary>Adds the lines through one edge's fall that lie beyond the lines already there and within the span's reach.</summary>
        private static int Fall(float[] into, int count, float edge, float to, float deviation)
        {
            float last = count > 0 ? into[count - 1] : float.NegativeInfinity;
            for (int index = 0; index < LinesPerEdge; index++)
            {
                float at = edge + (((index * Step) - Reach) * deviation);
                if (at > last + (0.01f * deviation) && at <= to + (Reach * deviation))
                {
                    into[count++] = at;
                    last = at;
                }
            }

            return count;
        }

        /// <summary>The share of a Gaussian of the deviation, centred at the point, that lies between the span's two edges.</summary>
        internal static float ShareBetween(float at, float from, float to, float deviation) =>
            Mathf.Clamp01(Cumulative((to - at) / deviation) - Cumulative((from - at) / deviation));

        /// <summary>The standard normal distribution's share below z, through erf (Abramowitz and Stegun 7.1.26, within 1.5e-7).</summary>
        private static float Cumulative(float z)
        {
            float x = Mathf.Abs(z) / Mathf.Sqrt(2f);
            float t = 1f / (1f + (0.3275911f * x));
            float sum = (1.061405429f * t) - 1.453152027f;
            sum = (sum * t) + 1.421413741f;
            sum = (sum * t) - 0.284496736f;
            sum = (sum * t) + 0.254829592f;
            float erf = 1f - (sum * t * Mathf.Exp(-x * x));
            return z >= 0f ? 0.5f * (1f + erf) : 0.5f * (1f - erf);
        }
    }
}
