using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using UnityEngine;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// What a ground's pattern shows through round holes in a paper that lies on it (docs/design-q198/pick/shop.html, "paper"): the
    /// parts of its shapes within the holes, where they are seen on the paper. The paper itself is whole, and they are drawn
    /// on it: Unity's panels cut a shape to another only by drawing both once more for each.
    /// </summary>
    internal static class PatternThroughHoles
    {
        /// <summary>The sides of a hole: none strays more than a sixth of a unit from the widest one's circle.</summary>
        private const int Sides = 32;

        /// <param name="pattern">The pattern, its places told from the upper left corner of the first cell.</param>
        /// <param name="middles">The holes' middles on the paper.</param>
        /// <param name="radius">How large each hole is.</param>
        /// <param name="paper">How the paper lies on the ground, told from the same corner.</param>
        public static GroundPattern Of(GroundPattern pattern, IReadOnlyList<Vector2> middles, float radius, PaperOnGround paper)
        {
            Hole[] holes = middles.Select(middle => new Hole(paper.ToTheGround(middle), radius)).ToArray();
            return new GroundPattern(pattern.Layers.Select(layer => PartOf(layer, holes, paper)).ToArray());
        }

        private static PatternLayer PartOf(PatternLayer layer, Hole[] holes, PaperOnGround paper) => layer switch
        {
            PatternLayer.Polygons polygons => new PatternLayer.Polygons(layer.Tone, SeenOf(polygons.Shapes, holes, paper).ToArray()),
            PatternLayer.Ribbons ribbons => AreaOf(layer.Tone, SeenOf(ribbons.Outlines.SelectMany(AcrossARibbon), holes, paper)),
            PatternLayer.Lines lines => AreaOf(layer.Tone, SeenOf(lines.Outlines.SelectMany(AcrossARibbon), holes, paper)),
            PatternLayer.Area area => AreaOf(layer.Tone, SeenOf(TrianglesOf(area), holes, paper)),
            _ => throw new ArgumentOutOfRangeException(nameof(layer), "The pattern has a layer that no hole can show."),
        };

        /// <summary>The parts of the shapes that lie within a hole, on the paper.</summary>
        private static IEnumerable<Vector2[]> SeenOf(IEnumerable<Vector2[]> shapes, Hole[] holes, PaperOnGround paper)
        {
            foreach (Vector2[] shape in shapes)
            {
                Rect bound = BoundOf(shape);
                foreach (Hole hole in holes)
                {
                    if (hole.MayShow(bound))
                    {
                        Vector2[] seen = Shapes.ClipToConvex(shape, hole.Outline, hole.Outline.Length);
                        if (seen.Length >= 3)
                        {
                            yield return Array.ConvertAll(seen, paper.ToThePaper);
                        }
                    }
                }
            }
        }

        /// <summary>The four-cornered pieces a ribbon is made of, one between each corner of its side and the next.</summary>
        private static IEnumerable<Vector2[]> AcrossARibbon(Vector2[] outline)
        {
            int last = outline.Length - 1;
            for (int index = 0; index < (outline.Length / 2) - 1; index++)
            {
                yield return new[] { outline[index], outline[index + 1], outline[last - index - 1], outline[last - index] };
            }
        }

        private static IEnumerable<Vector2[]> TrianglesOf(PatternLayer.Area area)
        {
            for (int index = 0; index < area.Triangles.Count; index += 3)
            {
                yield return new[] { area.Corners[area.Triangles[index]], area.Corners[area.Triangles[index + 1]], area.Corners[area.Triangles[index + 2]] };
            }
        }

        /// <summary>These convex shapes as triangles, each shape's own from its first corner.</summary>
        private static PatternLayer.Area AreaOf(int tone, IEnumerable<Vector2[]> shapes)
        {
            var corners = new List<Vector2>();
            var triangles = new List<int>();
            var outlines = new List<Vector2[]>();
            foreach (Vector2[] shape in shapes)
            {
                if (Shapes.SignedArea(shape, shape.Length) < 0f)
                {
                    Array.Reverse(shape);
                }

                int first = corners.Count;
                corners.AddRange(shape);
                outlines.Add(shape);
                for (int corner = 1; corner < shape.Length - 1; corner++)
                {
                    triangles.Add(first);
                    triangles.Add(first + corner);
                    triangles.Add(first + corner + 1);
                }
            }

            return new PatternLayer.Area(tone, corners, triangles, outlines);
        }

        private static Rect BoundOf(Vector2[] shape) =>
            Rect.MinMaxRect(shape.Min(corner => corner.x), shape.Min(corner => corner.y), shape.Max(corner => corner.x), shape.Max(corner => corner.y));

        /// <summary>A hole on the ground.</summary>
        private sealed class Hole
        {
            private readonly Rect _bound;

            public Hole(Vector2 middle, float radius)
            {
                _bound = new Rect(middle.x - radius, middle.y - radius, 2f * radius, 2f * radius);
                Outline = Enumerable.Range(0, Sides)
                    .Select(side => 2f * Mathf.PI * side / Sides)
                    .Select(angle => middle + (radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))))
                    .ToArray();
            }

            public Vector2[] Outline { get; }

            /// <summary>Whether a shape within this bound may reach into the hole.</summary>
            public bool MayShow(Rect bound) => _bound.Overlaps(bound);
        }
    }
}
