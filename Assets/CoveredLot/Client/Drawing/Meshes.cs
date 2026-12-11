using System.Collections.Generic;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>Draws a mesh built in lists, a bevel's (<see cref="BevelMesh"/>) or a polygon's fill (<see cref="FillMesh"/>).</summary>
    internal static class Meshes
    {
        /// <summary>Copies the vertices and the triangles' indices into a mesh the context allocates; nothing when there are no triangles.</summary>
        public static void Draw(MeshGenerationContext context, IReadOnlyList<Vertex> vertices, IReadOnlyList<ushort> indices)
        {
            if (indices.Count == 0)
            {
                return;
            }

            MeshWriteData data = context.Allocate(vertices.Count, indices.Count);
            if (data.vertexCount == 0)
            {
                // Unity's sign that the allocation failed for want of memory: this frame goes without the mesh, as it would
                // without a Painter2D shape.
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
