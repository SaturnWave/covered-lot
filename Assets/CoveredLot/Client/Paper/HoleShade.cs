using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The shadow that a paper throws on the ground seen through round holes in it. The paper hangs over the ground, and what
    /// light falls through a hole falls lower than the hole lies: the hole's top is in the full shadow, and its foot in the
    /// less of it, the larger the hole is.
    /// </summary>
    internal static class HoleShade
    {
        /// <summary>The points on each ring round a hole's middle at which the shadow's strength is worked out.</summary>
        private const int Sides = 24;

        /// <summary>How far to each side of the hole's edge the shadow fades out, in units, so that the edge stays smooth: about half a pixel.</summary>
        private const float Fade = 0.25f;

        /// <summary>Half the side of a square as large as a circle of the radius 1, whose blurred light is worked out in place of the circle's.</summary>
        private static readonly float HalfSquare = Mathf.Sqrt(Mathf.PI) / 2f;

        /// <param name="context">What is drawn into.</param>
        /// <param name="middles">The holes' middles.</param>
        /// <param name="radius">How large each of them is.</param>
        /// <param name="cut">The paper's cut, which says how far under it its shadow lies and how soft it is.</param>
        /// <param name="shadow">The paper's shadow where no light falls.</param>
        public static void Draw(MeshGenerationContext context, IReadOnlyList<Vector2> middles, float radius, PaperCut cut, Color shadow)
        {
            var vertices = new List<Vertex>();
            var indices = new List<ushort>();
            foreach (Vector2 middle in middles)
            {
                int inner = vertices.Count + 1;
                Add(middle, Vector2.zero, StrengthAt(Vector2.zero, radius, cut));
                AddRing(middle, radius / 2f, isTheLast: false);
                AddRing(middle, radius - Fade, isTheLast: false);
                AddRing(middle, radius + Fade, isTheLast: true);
                for (int side = 0; side < Sides; side++)
                {
                    int next = (side + 1) % Sides;
                    AddTriangle(inner - 1, inner + side, inner + next);
                    AddBand(inner, side, next);
                    AddBand(inner + Sides, side, next);
                }
            }

            Meshes.Draw(context, vertices, indices);

            void AddRing(Vector2 middle, float away, bool isTheLast)
            {
                for (int side = 0; side < Sides; side++)
                {
                    Vector2 from = Crescent.On(Vector2.zero, away, 2f * Mathf.PI * side / Sides);
                    Add(middle, from, isTheLast ? 0f : StrengthAt(from, radius, cut));
                }
            }

            void Add(Vector2 middle, Vector2 from, float strength)
            {
                Color tint = shadow;
                tint.a *= strength;
                vertices.Add(new Vertex { position = new Vector3(middle.x + from.x, middle.y + from.y, Vertex.nearZ), tint = tint });
            }

            // Between one side of a ring, whose points begin here, and the next ring's.
            void AddBand(int ring, int side, int next)
            {
                AddTriangle(ring + side, ring + Sides + side, ring + Sides + next);
                AddTriangle(ring + side, ring + Sides + next, ring + next);
            }

            void AddTriangle(int one, int other, int third)
            {
                indices.Add((ushort)one);
                indices.Add((ushort)other);
                indices.Add((ushort)third);
            }
        }

        /// <summary>How much of the paper's shadow is left on the ground this far from under a hole's middle: the share of the light that the paper round the hole keeps off.</summary>
        internal static float StrengthAt(Vector2 from, float radius, PaperCut cut)
        {
            float half = HalfSquare * radius;
            float across = SoftShadow.ShareBetween(from.x, -half, half, cut.ShadowDeviation);
            float down = SoftShadow.ShareBetween(from.y, cut.ShadowDrop - half, cut.ShadowDrop + half, cut.ShadowDeviation);
            return 1f - (across * down);
        }
    }
}
