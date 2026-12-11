using System.Reflection;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The vertices a filled shape's edges are smoothed with, as Painter2D smooths its fills (<see cref="FillMesh"/>).
    /// Unity's UI shader smooths a triangle whose vertices are marked as arcs (the third byte of Vertex's flags): it blends
    /// the vertices' circles across the triangle and covers each pixel by how far, in pixels, the blended point lies inside
    /// the unit circle's edge, fully from half a pixel inside and not at all from half a pixel outside. A triangle from a
    /// straight side to a point inside the shape takes (0, 1) at the side's ends and (0, 0) at the point, so the circle's
    /// edge lies along the side; the fringe outside the side reaches (1, 2) at its outer edge. A circle's z and w, an inner
    /// circle, are unused. Vertex keeps flags and circle internal, so the three vertices are made here by reflection, once,
    /// as Painter2D's fills make them on Unity 6000.3; <see cref="OnThisUnity"/> is none on a Unity whose Vertex lacks them.
    /// </summary>
    internal readonly struct ArcVertices
    {
        /// <summary>Painter2D's mark for a circle a vertex does not use: the shader leaves out any below -9999.</summary>
        private const float Unused = -9999.9f;

        /// <summary>The third byte of Vertex's flags that marks a vertex as an arc's.</summary>
        private const byte ArcMark = 1;

        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private ArcVertices(Vertex edge, Vertex apex, Vertex fringe)
        {
            Edge = edge;
            Apex = apex;
            Fringe = fringe;
        }

        /// <summary>The three vertices, made once, or none when this Unity's Vertex has no flags and circle to mark them with.</summary>
        public static Option<ArcVertices> OnThisUnity { get; } = Make();

        /// <summary>A vertex at an end of a side on the shape's outline: circle (0, 1).</summary>
        public Vertex Edge { get; }

        /// <summary>The point inside the shape that a triangle smoothed along its side on the outline reaches: circle (0, 0).</summary>
        public Vertex Apex { get; }

        /// <summary>A vertex at the outer edge of a side's fringe: circle (1, 2).</summary>
        public Vertex Fringe { get; }

        private static Option<ArcVertices> Make()
        {
            FieldInfo? flags = typeof(Vertex).GetField("flags", InstanceFields);
            FieldInfo? circle = typeof(Vertex).GetField("circle", InstanceFields);
            if (flags == null || circle == null || flags.FieldType != typeof(Color32) || circle.FieldType != typeof(Vector4))
            {
                return Option.None<ArcVertices>();
            }

            return Option.Some(new ArcVertices(Arc(flags, circle, 0f, 1f), Arc(flags, circle, 0f, 0f), Arc(flags, circle, 1f, 2f)));
        }

        /// <summary>
        /// A vertex marked as an arc, its circle at (x, y) and its inner circle unused. Vertex's flags are a Color32 that holds
        /// marks, not a colour; the arc's mark is set in the new vertex's own, as the Client constructs no Color32 (its rules).
        /// </summary>
        private static Vertex Arc(FieldInfo flags, FieldInfo circle, float x, float y)
        {
            object vertex = new Vertex();
            var marks = (Color32)flags.GetValue(vertex);
            marks.b = ArcMark;
            flags.SetValue(vertex, marks);
            circle.SetValue(vertex, new Vector4(x, y, Unused, Unused));
            return (Vertex)vertex;
        }
    }
}
