using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Grounds
{
    /// <summary>
    /// Draws a ground's pattern on the top of a slab. The shapes that no line parts go into one mesh, as far as Unity allows: a
    /// slab has up to a thousand stones, and a mesh for each would cost the panel more than the stones do.
    /// </summary>
    internal static class PatternPainter
    {
        private static readonly FillMesh Shape = new();
        private static readonly List<Vertex> Vertices = new();
        private static readonly List<ushort> Indices = new();

        /// <summary>Draws what this ground has on a slab in this place, nothing for a ground of one flat tone.</summary>
        /// <param name="context">What is drawn into.</param>
        /// <param name="ground">The ground, its colours read.</param>
        /// <param name="place">The slab.</param>
        /// <param name="corner">Where the upper left corner of the first cell lies.</param>
        public static void Draw(MeshGenerationContext context, GroundInk ground, PatternPlace place, Vector2 corner) =>
            Draw(context, ground, GroundPatterns.Of(ground.Skin, place), corner);

        /// <summary>Draws this pattern in the ground's tones, its places told from the corner.</summary>
        public static void Draw(MeshGenerationContext context, GroundInk ground, GroundPattern pattern, Vector2 corner)
        {
            foreach (PatternLayer layer in pattern.Layers)
            {
                Color tone = ground.ToneOf(layer.Tone);
                switch (layer)
                {
                    case PatternLayer.Polygons polygons:
                        foreach (Vector2[] shape in polygons.Shapes)
                        {
                            AddShape(context, shape, corner, tone, Shape.Build(shape, shape.Length, corner, tone));
                        }

                        break;
                    case PatternLayer.Ribbons ribbons:
                        foreach (Vector2[] ribbon in ribbons.Outlines)
                        {
                            AddShape(context, ribbon, corner, tone, Shape.BuildRibbon(ribbon, corner, tone));
                        }

                        break;
                    case PatternLayer.Area area:
                        AddArea(context, area, corner, tone);
                        break;
                    case PatternLayer.Lines lines:
                        DrawMesh(context);
                        Stroke(context.painter2D, lines, corner, tone);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(pattern), "The pattern has a layer that cannot be drawn.");
                }
            }

            DrawMesh(context);
        }

        /// <summary>Adds the mesh of a shape that has just been built, or draws the shape in its turn when it has none.</summary>
        private static void AddShape(MeshGenerationContext context, Vector2[] shape, Vector2 corner, Color tone, bool isBuilt)
        {
            if (!isBuilt)
            {
                // Painter2D draws what has no mesh, in its turn.
                DrawMesh(context);
                Shapes.FillPolygon(context, shape, shape.Length, corner, tone);
                return;
            }

            if (Vertices.Count + Shape.Vertices.Count > FillMesh.MostVertices)
            {
                DrawMesh(context);
            }

            int start = Vertices.Count;
            Vertices.AddRange(Shape.Vertices);
            foreach (ushort index in Shape.Indices)
            {
                Indices.Add((ushort)(start + index));
            }
        }

        private static void AddArea(MeshGenerationContext context, PatternLayer.Area area, Vector2 corner, Color tone)
        {
            // The corners from this one on are in the mesh, up to the next one, each as many places on as the first is.
            int first = 0;
            int next = 0;
            int start = Vertices.Count;
            for (int index = 0; index < area.Triangles.Count; index += 3)
            {
                int last = Mathf.Max(area.Triangles[index + 1], area.Triangles[index + 2]);
                if (start + last - first >= FillMesh.MostVertices)
                {
                    DrawMesh(context);
                    first = area.Triangles[index];
                    next = first;
                    start = 0;
                }

                for (; next <= last; next++)
                {
                    Vector2 at = corner + area.Corners[next];
                    Vertices.Add(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = tone });
                }

                for (int place = index; place < index + 3; place++)
                {
                    Indices.Add((ushort)(start + area.Triangles[place] - first));
                }
            }
        }

        private static void Stroke(Painter2D painter, PatternLayer.Lines lines, Vector2 corner, Color tone)
        {
            painter.strokeColor = tone;
            painter.lineWidth = lines.Width;
            painter.lineCap = LineCap.Butt;
            painter.lineJoin = LineJoin.Miter;
            painter.BeginPath();
            foreach (Vector2[] run in lines.Runs)
            {
                painter.MoveTo(corner + run[0]);
                for (int point = 1; point < run.Length; point++)
                {
                    painter.LineTo(corner + run[point]);
                }
            }

            painter.Stroke();
        }

        /// <summary>Draws the shapes gathered so far, and begins anew.</summary>
        private static void DrawMesh(MeshGenerationContext context)
        {
            Meshes.Draw(context, Vertices, Indices);
            Vertices.Clear();
            Indices.Clear();
        }
    }
}
