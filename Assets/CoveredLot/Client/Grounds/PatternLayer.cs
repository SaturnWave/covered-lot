using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// The shapes of one tone that a pattern draws at once, over the layers before it. A tone is told by its number among the
    /// tones the sheet gives the ground (<see cref="Drawing.GroundInk.ToneOf"/>), counted from 0. Closed set.
    /// </summary>
    internal abstract class PatternLayer
    {
        private PatternLayer(int tone) => Tone = tone;

        public int Tone { get; }

        /// <summary>Polygons that do not cross themselves, their edges smoothed.</summary>
        public sealed class Polygons : PatternLayer
        {
            public Polygons(int tone, IReadOnlyList<Vector2[]> shapes)
                : base(tone) => Shapes = shapes;

            public IReadOnlyList<Vector2[]> Shapes { get; }
        }

        /// <summary>
        /// Ribbons, their edges smoothed. Each is one outline, along one of its sides and back along the other with as many
        /// corners, so that a corner lies across from the one as far from the outline's end as it is from its start.
        /// </summary>
        public sealed class Ribbons : PatternLayer
        {
            public Ribbons(int tone, IReadOnlyList<Vector2[]> outlines)
                : base(tone) => Outlines = outlines;

            public IReadOnlyList<Vector2[]> Outlines { get; }
        }

        /// <summary>
        /// A place of any outline, holes too, as triangles side by side. Its edges are not smoothed: it is for a tone so near
        /// to the one beside it that no edge is seen.
        /// </summary>
        public sealed class Area : PatternLayer
        {
            public Area(int tone, IReadOnlyList<Vector2> corners, IReadOnlyList<int> triangles, IReadOnlyList<Vector2[]> outlines)
                : base(tone)
            {
                Corners = corners;
                Triangles = triangles;
                Outlines = outlines;
            }

            public IReadOnlyList<Vector2> Corners { get; }

            /// <summary>
            /// Three numbers of corners each, clockwise on the screen. Triangles that share corners stand together, the lowest
            /// number of them all first in each, and the numbers rise from one such group to the next.
            /// </summary>
            public IReadOnlyList<int> Triangles { get; }

            /// <summary>The place's closed outlines, clockwise on the screen, and round a hole the other way.</summary>
            public IReadOnlyList<Vector2[]> Outlines { get; }
        }

        /// <summary>Lines of one width through points, cut square at their ends.</summary>
        public sealed class Lines : PatternLayer
        {
            private Vector2[][]? _outlines;

            public Lines(int tone, IReadOnlyList<Vector2[]> runs, float width)
                : base(tone)
            {
                Runs = runs;
                Width = width;
            }

            public IReadOnlyList<Vector2[]> Runs { get; }

            public float Width { get; }

            /// <summary>The outline of each line. Only a picture made pixel by pixel needs them, and asks once for each of its bands.</summary>
            public IReadOnlyList<Vector2[]> Outlines => _outlines ??= Runs.Select(run => Shapes.StrokeOutline(run, Width / 2f)).ToArray();

            /// <summary>One line round these corners. It goes on past where it began, along its first side, so that no corner is left open.</summary>
            public static Lines Round(int tone, IReadOnlyList<Vector2> corners, float width)
            {
                var run = new Vector2[corners.Count + 2];
                for (int index = 0; index < run.Length; index++)
                {
                    run[index] = corners[index % corners.Count];
                }

                return new Lines(tone, new[] { run }, width);
            }
        }
    }
}
