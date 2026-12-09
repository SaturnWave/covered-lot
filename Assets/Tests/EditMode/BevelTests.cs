using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The bevel's mesh (<see cref="Bevel"/>): the band a line wide along a top's outline, mitred at its corners, with a
    /// fringe a pixel wide on each side, coloured with the gradient down the outline; and, since Painter2D's gradient
    /// stroke kept a texture for good at each repaint on Unity 6000.3 (the leak the Pixel's long run crashed on), no
    /// figure of the game paints with a Painter2D gradient.
    /// </summary>
    [HostileCulture]
    public sealed class BevelTests
    {
        /// <summary>A pixel's size in units for these builds: the fringes' width.</summary>
        private const float Pixel = 0.5f;

        /// <summary>How far the band reaches either side of the outline: half the line and half a fringe.</summary>
        private const float Reach = (Bevel.Width / 2f) + (Pixel / 2f);

        private static readonly Color Light = new(1f, 1f, 1f, 0.6f);
        private static readonly Color Clear = new(1f, 1f, 1f, 0f);
        private static readonly Color Shade = new(0f, 0f, 0f, 0.3f);

        [Test]
        public void The_gradient_is_light_at_the_top_clear_a_third_down_shaded_at_the_bottom_and_held_beyond()
        {
            BevelInk ink = Colours();

            AssertColour(ink.At(0f), Light, "at the top");
            AssertColour(ink.At(Bevel.ClearAt / 2f), Color.Lerp(Light, Clear, 0.5f), "halfway to the clear");
            AssertColour(ink.At(Bevel.ClearAt), Clear, "a third of the way down");
            AssertColour(ink.At((1f + Bevel.ClearAt) / 2f), Color.Lerp(Clear, Shade, 0.5f), "halfway from the clear to the bottom");
            AssertColour(ink.At(1f), Shade, "at the bottom");
            AssertColour(ink.At(-0.5f), Light, "above the top");
            AssertColour(ink.At(1.5f), Shade, "below the bottom");
        }

        /// <summary>
        /// The rings tile the band: their triangles cover exactly the area between the outline moved out by the band's reach
        /// and the outline moved in by it, with no gap and no overlap, and reach no further.
        /// </summary>
        [Test]
        public void The_band_covers_the_strip_along_the_outline_with_no_gap_or_overlap()
        {
            BevelMesh mesh = Build(Square(10f), Vector2.zero);

            Rect bounds = Bounds(mesh);

            Assert.That(Covered(mesh), Is.EqualTo(Band(10f, 10f)).Within(1e-3f), "the area the triangles cover");
            Assert.That(bounds.xMin, Is.EqualTo(-Reach).Within(1e-4f), "the band's left");
            Assert.That(bounds.yMin, Is.EqualTo(-Reach).Within(1e-4f), "the band's top");
            Assert.That(bounds.xMax, Is.EqualTo(10f + Reach).Within(1e-4f), "the band's right");
            Assert.That(bounds.yMax, Is.EqualTo(10f + Reach).Within(1e-4f), "the band's bottom");
        }

        /// <summary>The band's two edges fade over a pixel: its outermost and innermost corners are clear, its line is not.</summary>
        [Test]
        public void The_band_fades_out_at_its_outer_and_inner_edges()
        {
            BevelMesh mesh = Build(Square(10f), Vector2.zero);

            IEnumerable<Vertex> edges = mesh.Vertices.Where(vertex => IsOn(vertex, -Reach) || IsOn(vertex, Reach));
            IEnumerable<Vertex> line = mesh.Vertices.Where(vertex => IsOn(vertex, -(Bevel.Width - Pixel) / 2f) || IsOn(vertex, (Bevel.Width - Pixel) / 2f));

            Assert.That(edges.Select(vertex => vertex.tint.a), Is.Not.Empty.And.All.EqualTo(0), "the alpha at the band's outer and inner edges");
            Assert.That(line.Where(vertex => vertex.position.y <= 0f).Select(vertex => vertex.tint.a), Is.Not.Empty.And.All.EqualTo(Byte(Light.a)), "the alpha of the line along the top");
        }

        /// <summary>
        /// Each vertex takes the gradient at its height (its alpha lowered only in the fringes), and no triangle spans one of
        /// the gradient's bends, so the GPU's straight blend across each triangle follows the gradient.
        /// </summary>
        [Test]
        public void Each_vertex_takes_the_gradient_at_its_height_and_no_triangle_spans_a_bend()
        {
            const float top = 5f;
            const float height = 10f;
            BevelInk ink = Colours();

            BevelMesh mesh = Build(Square(height), new Vector2(3f, top));

            foreach (Vertex vertex in mesh.Vertices)
            {
                Color expected = ink.At((vertex.position.y - top) / height);
                string at = "the vertex at " + vertex.position.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(vertex.tint.r, Is.EqualTo(Byte(expected.r)).Within(1), at + ": red");
                Assert.That(vertex.tint.g, Is.EqualTo(Byte(expected.g)).Within(1), at + ": green");
                Assert.That(vertex.tint.b, Is.EqualTo(Byte(expected.b)).Within(1), at + ": blue");
                Assert.That(vertex.tint.a, Is.LessThanOrEqualTo(Byte(expected.a) + 1), at + ": alpha");
            }

            foreach (float bend in new[] { top, top + (Bevel.ClearAt * height), top + height })
            {
                Assert.That(Triangles(mesh).Count(triangle => triangle.Any(corner => corner.y < bend - 1e-4f) && triangle.Any(corner => corner.y > bend + 1e-4f)), Is.Zero, "the triangles across the bend at " + bend.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        /// A nose cut by 0 repeats its corners, and an outline may run either way round: the band is the same, its triangles
        /// all clockwise on the screen.
        /// </summary>
        [Test]
        public void A_nose_cut_to_nothing_or_an_outline_run_the_other_way_round_gives_the_same_band()
        {
            var nose = new Vector2[6];
            Shapes.Nose(nose, 40f, 20f, Facing.East, 0f);
            Vector2[] backwards = Square(10f).Reverse().ToArray();

            BevelMesh uncut = Build(nose, Vector2.zero);
            BevelMesh reversed = Build(backwards, Vector2.zero);

            Assert.That(Covered(uncut), Is.EqualTo(Band(40f, 20f)).Within(1e-3f), "the area the uncut nose's band covers");
            Assert.That(Covered(reversed), Is.EqualTo(Band(10f, 10f)).Within(1e-3f), "the area the reversed square's band covers");
            Assert.That(Triangles(uncut).Concat(Triangles(reversed)).All(triangle => TwiceArea(triangle) > 0f), Is.True, "whether every triangle turns clockwise on the screen");
        }

        [Test]
        public void An_outline_with_no_area_builds_nothing()
        {
            Vector2[] line = { new(0f, 0f), new(5f, 5f), new(10f, 10f) };

            BevelMesh mesh = Build(line, Vector2.zero);

            Assert.That(mesh.Vertices, Is.Empty, "the vertices");
            Assert.That(mesh.Indices, Is.Empty, "the indices");
        }

        /// <summary>
        /// Painter2D's gradients make a VectorImage and a texture at each Fill() or Stroke() on a MeshGenerationContext's
        /// painter, which stay until the panel goes (<see cref="Bevel"/>): no line of the game's code, comments aside, names
        /// a fill gradient.
        /// </summary>
        [Test]
        public void No_figure_of_the_game_paints_with_a_Painter2D_gradient()
        {
            string root = Path.Combine(Application.dataPath, "CoveredLot");
            var uses = new List<string>();

            foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string[] lines = File.ReadAllLines(file);
                for (int index = 0; index < lines.Length; index++)
                {
                    string code = lines[index].TrimStart();
                    if (!code.StartsWith("//", StringComparison.Ordinal) && code.IndexOf("FillGradient", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        uses.Add(Path.GetFileName(file) + ":" + (index + 1));
                    }
                }
            }

            Assert.That(uses, Is.Empty, "the lines that use a Painter2D fill gradient, which leaks a texture at each repaint");
        }

        private static BevelMesh Build(Vector2[] outline, Vector2 offset)
        {
            var mesh = new BevelMesh();
            mesh.Build(outline, outline.Length, offset, Colours(), Pixel);
            return mesh;
        }

        private static BevelInk Colours()
        {
            var ink = new Ink();
            IReadOnlyList<string> lacking = ink.Resolve(new SheetWithBevel());
            Assert.That(lacking, Is.Empty, "the colours the test sheet lacks");
            return BevelInk.Of(ink, GroundFade.None);
        }

        private static Vector2[] Square(float side) => new[] { new Vector2(0f, 0f), new Vector2(side, 0f), new Vector2(side, side), new Vector2(0f, side) };

        /// <summary>The area between a w x h box moved out by the band's reach and the box moved in by it.</summary>
        private static float Band(float w, float h) => ((w + (2f * Reach)) * (h + (2f * Reach))) - ((w - (2f * Reach)) * (h - (2f * Reach)));

        private static float Covered(BevelMesh mesh) => Triangles(mesh).Sum(triangle => Mathf.Abs(TwiceArea(triangle)) / 2f);

        private static IEnumerable<Vector2[]> Triangles(BevelMesh mesh)
        {
            for (int index = 0; index + 2 < mesh.Indices.Count; index += 3)
            {
                yield return new[] { Corner(mesh, index), Corner(mesh, index + 1), Corner(mesh, index + 2) };
            }
        }

        private static Vector2 Corner(BevelMesh mesh, int index) => mesh.Vertices[mesh.Indices[index]].position;

        /// <summary>Twice the triangle's area, positive when its corners run clockwise on the screen, whose y runs down.</summary>
        private static float TwiceArea(Vector2[] triangle)
        {
            Vector2 b = triangle[1] - triangle[0];
            Vector2 c = triangle[2] - triangle[0];
            return (b.x * c.y) - (b.y * c.x);
        }

        private static Rect Bounds(BevelMesh mesh)
        {
            IEnumerable<Vector3> positions = mesh.Vertices.Select(vertex => vertex.position);
            return Rect.MinMaxRect(positions.Min(p => p.x), positions.Min(p => p.y), positions.Max(p => p.x), positions.Max(p => p.y));
        }

        /// <summary>Whether a vertex lies on the 10-unit square's outline moved out (or, negative, in) by a distance.</summary>
        private static bool IsOn(Vertex vertex, float distance)
        {
            float low = -distance;
            float high = 10f + distance;
            bool withinX = vertex.position.x >= low - 1e-4f && vertex.position.x <= high + 1e-4f;
            bool withinY = vertex.position.y >= low - 1e-4f && vertex.position.y <= high + 1e-4f;
            bool onSide = Mathf.Abs(vertex.position.x - low) < 1e-4f || Mathf.Abs(vertex.position.x - high) < 1e-4f;
            bool onEnd = Mathf.Abs(vertex.position.y - low) < 1e-4f || Mathf.Abs(vertex.position.y - high) < 1e-4f;
            return withinX && withinY && (onSide || onEnd);
        }

        private static byte Byte(float channel) => (byte)Mathf.Round(Mathf.Clamp01(channel) * 255f);

        private static void AssertColour(Color actual, Color expected, string where)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(1e-5f), where + ": red");
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(1e-5f), where + ": green");
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(1e-5f), where + ": blue");
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(1e-5f), where + ": alpha");
        }

        /// <summary>A sheet that gives the bevel's three colours as the game's sheet does, every other colour white, and nothing of any other kind.</summary>
        private sealed class SheetWithBevel : ICustomStyle
        {
            bool ICustomStyle.TryGetValue(CustomStyleProperty<Color> property, out Color value)
            {
                value = property.name switch
                {
                    "--cl-bevel-top" => Light,
                    "--cl-bevel-clear" => Clear,
                    "--cl-bevel-bottom" => Shade,
                    _ => Color.white,
                };
                return true;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<float> property, out float value)
            {
                value = 0f;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<int> property, out int value)
            {
                value = 0;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<bool> property, out bool value)
            {
                value = false;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<string> property, out string value)
            {
                value = string.Empty;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<Texture2D> property, out Texture2D value)
            {
                value = null!;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<Sprite> property, out Sprite value)
            {
                value = null!;
                return false;
            }

            bool ICustomStyle.TryGetValue(CustomStyleProperty<VectorImage> property, out VectorImage value)
            {
                value = null!;
                return false;
            }

            bool ICustomStyle.TryGetValue<T>(CustomStyleProperty<T> property, out T value)
            {
                value = default!;
                return false;
            }
        }
    }
}
