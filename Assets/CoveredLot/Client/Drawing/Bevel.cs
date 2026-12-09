using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The bevel along a top's edge (the design's bevel): a line <see cref="Width"/> units wide centred on the top's
    /// outline, light at the outline's top, clear <see cref="ClearAt"/> of the way down and shaded at its bottom. It is
    /// drawn as a mesh whose vertices carry the gradient's colours (<see cref="BevelMesh"/>), not with Painter2D's gradient
    /// stroke, which leaks on Unity 6000.3: each Stroke() with a strokeFillGradient on a MeshGenerationContext's painter
    /// makes a VectorImage and a 64x1 texture, which the painter frees only when it is disposed, and a panel's painter lasts
    /// as long as the panel. Every repaint of a bevel so kept one more texture for good: the editor's long run held 60,350
    /// of them after 25 minutes, with 1.6 GB of graphics memory, and the bot's long run on the Pixel crashed.
    /// </summary>
    public static class Bevel
    {
        /// <summary>The line's width, in units, as the stroke's was.</summary>
        public const float Width = 1.6f;

        /// <summary>How far down the outline the light has faded clear, as a fraction of the outline's height.</summary>
        public const float ClearAt = 0.34f;

        /// <summary>
        /// The one mesh every figure's bevel is built in: generateVisualContent runs on the main thread, one element at a
        /// time, and a bevel's mesh is copied out before the next is built, so once its lists have grown to a bevel's size a
        /// repaint allocates nothing.
        /// </summary>
        private static readonly BevelMesh Mesh = new();

        /// <summary>Draws the bevel along the closed, convex outline of the first count points, moved by the offset.</summary>
        public static void Draw(MeshGenerationContext context, Vector2[] outline, int count, Vector2 offset, BevelInk ink)
        {
            Mesh.Build(outline, count, offset, ink, 1f / context.visualElement.scaledPixelsPerPoint);
            IReadOnlyList<Vertex> vertices = Mesh.Vertices;
            IReadOnlyList<ushort> indices = Mesh.Indices;
            if (indices.Count == 0)
            {
                return;
            }

            MeshWriteData data = context.Allocate(vertices.Count, indices.Count);
            if (data.vertexCount == 0)
            {
                // Unity's sign that the allocation failed for want of memory: this frame goes without the bevel, as a
                // Painter2D stroke would.
                return;
            }

            for (int index = 0; index < vertices.Count; index++)
            {
                data.SetNextVertex(vertices[index]);
            }

            for (int index = 0; index < indices.Count; index++)
            {
                data.SetNextIndex(indices[index]);
            }
        }
    }
}
