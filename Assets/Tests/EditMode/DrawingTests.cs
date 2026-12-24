using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The drawing kit's contracts (the review before the design's merge, findings 16 and 19): the ink names each colour a
    /// sheet lacks and stays unresolved, so drawing nothing, until none is missing, which the screen host logs; and a path's
    /// arc is drawn only when it is circular and unturned, as every icon's is, where any other throws, as a command the
    /// painter cannot draw does.
    /// </summary>
    [HostileCulture]
    public sealed class DrawingTests
    {
        [Test]
        public void The_ink_names_each_colour_the_sheet_lacks_and_stays_unresolved_until_none_is_missing()
        {
            var ink = new Ink();

            IReadOnlyList<string> lacking = ink.Resolve(new SheetLacking("--cl-concrete-top", "--cl-blue-side"));
            bool resolvedWhileLacking = ink.IsResolved;
            IReadOnlyList<string> none = ink.Resolve(new SheetLacking());

            Assert.That(lacking, Is.EquivalentTo(new[] { "--cl-concrete-top", "--cl-blue-side" }), "the colours the ink names as lacking");
            Assert.That(resolvedWhileLacking, Is.False, "whether the ink is resolved while the sheet lacks two colours");
            Assert.That(none, Is.Empty, "the colours lacking from a sheet that has every one");
            Assert.That(ink.IsResolved, Is.True, "whether the ink is resolved once none is lacking");
        }

        [Test]
        public void A_path_s_arc_is_drawn_only_when_it_is_circular_and_unturned()
        {
            using var painter = new Painter2D();
            painter.BeginPath();

            Assert.DoesNotThrow(() => Shapes.AddPath(painter, PathData.Parse("M0 0a4 4 0 0 1 8 0"), Vector2.zero, 1f), "a circular arc");
            Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.AddPath(painter, PathData.Parse("M0 0a4 2 0 0 1 8 0"), Vector2.zero, 1f), "an arc whose radii differ");
            Assert.Throws<ArgumentOutOfRangeException>(() => Shapes.AddPath(painter, PathData.Parse("M0 0a4 4 30 0 1 8 0"), Vector2.zero, 1f), "an arc turned by 30 degrees");
        }

        /// <summary>
        /// A letter's outline is filled as polygons (the home plate's O, round 3): a curve is cut into chords that keep within
        /// the tolerance of it (Wang's bound), a contour that ends where it began leaves that point out, so that no edge has
        /// no length, and a subpath of fewer than three points makes no contour.
        /// </summary>
        [Test]
        public void A_contour_cuts_its_curves_into_chords_within_the_tolerance_and_leaves_out_its_closing_point()
        {
            const float tolerance = 0.02f;
            var origin = new Vector2(5f, 5f);
            const float scale = 2f;
            Vector2 At(float x, float y) => origin + (new Vector2(x, y) * scale);

            List<Vector2[]> contours = Shapes.Contours(PathData.Parse("M0 0Q10 10 20 0ZM30 0C30 8 40 8 40 0ZM0 30L10 30L10 40L0 30ZM50 0L60 0"), origin, scale, tolerance);

            Assert.That(contours.Count, Is.EqualTo(3), "the contours: the quadratic's, the cubic's and the triangle's, not the open line's");
            Assert.That(contours[0].Length, Is.GreaterThan(3), "the quadratic's points: cut into chords");
            Assert.That(Stray(contours[0], t => Quadratic(At(0f, 0f), At(10f, 10f), At(20f, 0f), t)), Is.LessThanOrEqualTo(tolerance + 1e-4f), "how far the quadratic's chords stray from it");
            Assert.That(Stray(contours[1], t => Cubic(At(30f, 0f), At(30f, 8f), At(40f, 8f), At(40f, 0f), t)), Is.LessThanOrEqualTo(tolerance + 1e-4f), "how far the cubic's chords stray from it");
            Assert.That(contours[2], Is.EqualTo(new[] { At(0f, 30f), At(10f, 30f), At(10f, 40f) }), "the triangle's corners, its closing point left out");
        }

        /// <summary>A polygon clipped to a convex one keeps what lies inside it, cut straight along its edges, whichever way its corners run.</summary>
        [Test]
        public void A_polygon_clipped_to_a_convex_one_keeps_what_lies_inside_it_either_way_round()
        {
            Vector2[] square = { new(0f, 0f), new(10f, 0f), new(10f, 10f), new(0f, 10f) };
            Vector2[] corner = { new(0f, 0f), new(15f, 0f), new(0f, 15f) };
            Vector2[] cornerTurned = { new(0f, 15f), new(15f, 0f), new(0f, 0f) };
            Vector2[] away = { new(20f, 20f), new(30f, 20f), new(20f, 30f) };

            Vector2[] kept = Shapes.ClipToConvex(square, corner, 3);
            Vector2[] keptTurned = Shapes.ClipToConvex(square, cornerTurned, 3);

            Assert.That(Mathf.Abs(Shapes.SignedArea(kept, kept.Length)), Is.EqualTo(87.5f).Within(1e-3f), "the area kept: the square less its corner past x + y = 15");
            Assert.That(Mathf.Abs(Shapes.SignedArea(keptTurned, keptTurned.Length)), Is.EqualTo(87.5f).Within(1e-3f), "the area kept by the same triangle, its corners turned the other way");
            Assert.That(Shapes.ClipToConvex(square, away, 3), Is.Empty, "what a triangle clear of the square keeps of it");
        }

        /// <summary>
        /// A dashed outline dashes from the first corner round (6 on, 5 off round a square of 20): a dash that reaches a
        /// corner turns it, as one stroke with a mitred corner, the last dash runs on into the first where the outline closes
        /// in a dash, and every dash's outline is wound the same way, as long as its dash by the width (45 units of dashes,
        /// 2 wide), so that one fill covers each point once.
        /// </summary>
        [Test]
        public void A_dashed_outline_turns_its_corners_and_closes_into_its_first_dash_each_dash_wound_one_way()
        {
            Vector2[] square = { new(0f, 0f), new(20f, 0f), new(20f, 20f), new(0f, 20f) };

            List<Vector2[]> sides = Shapes.DashedSides(square, 4, Vector2.zero, 6f, 5f);
            List<Vector2[]> outlines = Shapes.DashedOutlines(square, 4, Vector2.zero, 2f, 6f, 5f);

            Assert.That(sides.Count, Is.EqualTo(8), "the dashes round the square");
            Assert.That(sides[5], Is.EqualTo(new[] { new Vector2(5f, 20f), new Vector2(0f, 20f), new Vector2(0f, 19f) }), "the dash that turns the square's last corner");
            Assert.That(sides[7], Is.EqualTo(new[] { new Vector2(0f, 3f), new Vector2(0f, 0f) }), "the last dash, which ends where the first begins");
            Assert.That(outlines.Count, Is.EqualTo(7), "the dashes' outlines: the last runs on into the first");
            Assert.That(outlines.TrueForAll(outline => Shapes.SignedArea(outline, outline.Length) > 0f), Is.True, "whether every outline is wound clockwise on the screen");
            Assert.That(outlines.Sum(outline => Shapes.SignedArea(outline, outline.Length)), Is.EqualTo(90f).Within(1e-3f), "the outlines' area: 45 units of dashes, 2 wide");
            Assert.That(outlines[0].Any(point => Vector2.Distance(point, new Vector2(-1f, -1f)) < 1e-4f), Is.True, "whether the joined first dash has its mitred corner out past the square's first corner");
        }

        /// <summary>
        /// The heart of a life still to come is a dashed line thicker than the places along its curves are apart, so that at its cleft
        /// the line's inner side would run back over itself: each dash is a shape that can be filled whole (Q178), and is as large
        /// as its length by the line's width.
        /// </summary>
        [TestCase(3.4f)]
        [TestCase(2.5f)]
        public void Every_dash_of_a_life_s_heart_can_be_filled(float width)
        {
            Vector2[] heart = Shapes.Contours(LifeHeart.Path, Vector2.zero, 2f, 0.02f)[0];
            float length = heart.Select((point, index) => Vector2.Distance(point, heart[(index + 1) % heart.Length])).Sum();
            float dash = length / 12f * 0.6f;
            var mesh = new FillMesh();

            List<Vector2[]> dashes = Shapes.DashedOutlines(heart, heart.Length, Vector2.zero, width, dash, (length / 12f) - dash);

            Assert.That(dashes.Count, Is.EqualTo(12), "the dashes");
            Assert.That(dashes.Where(outline => !mesh.Build(outline, outline.Length, Vector2.zero, Color.white)), Is.Empty, "the dashes that no mesh fills");
            Assert.That(dashes.Select(outline => Shapes.SignedArea(outline, outline.Length)), Is.All.EqualTo(dash * width).Within(4f).Percent, "each dash's area");
        }

        /// <summary>
        /// The sides of this square are a hair longer than a dash and a gap. What rounding so leaves over at its corners is no dash
        /// of its own, nor the end of one: every dash is as wide at its ends as the line.
        /// </summary>
        [Test]
        public void What_rounding_leaves_over_at_a_corner_is_part_of_no_dash()
        {
            const float side = 10.000002f;
            Vector2[] square = { new(0f, 0f), new(side, 0f), new(side, side), new(0f, side) };

            List<Vector2[]> dashes = Shapes.DashedOutlines(square, 4, Vector2.zero, 2f, 6f, 4f);

            Assert.That(dashes.Count, Is.EqualTo(4), "the dashes");
            Assert.That(dashes.Select(outline => Shapes.SignedArea(outline, outline.Length)), Is.All.EqualTo(12f).Within(0.01f), "each dash's area: 6 long and 2 wide");
        }

        /// <summary>The tick's ends are drawn square (SVG's square caps): each open end moves out along its line by half the stroke's width, and a closed subpath keeps its points.</summary>
        [Test]
        public void Lines_with_square_ends_reach_out_along_each_open_end_and_leave_a_closed_subpath_as_it_is()
        {
            List<(Vector2[] Points, bool Closed)> runs = Shapes.RunsWithSquareEnds(PathData.Parse("M20 6L9 17L4 12M0 0L4 0L4 4Z"), Vector2.zero, 0.5f, 1.7f);

            Vector2[] tick = runs[0].Points;
            Assert.That(runs.Count, Is.EqualTo(2), "the subpaths");
            Assert.That(runs.Select(run => run.Closed), Is.EqualTo(new[] { false, true }), "whether each subpath is closed: the tick open, the square closed");
            Assert.That(Vector2.Distance(tick[0], new Vector2(10f, 3f)), Is.EqualTo(1.7f).Within(1e-4f), "how far the tick's first end moved out");
            Assert.That(Vector2.Dot((tick[0] - new Vector2(10f, 3f)).normalized, (new Vector2(10f, 3f) - tick[1]).normalized), Is.EqualTo(1f).Within(1e-4f), "whether it moved out along the first line");
            Assert.That(tick[1], Is.EqualTo(new Vector2(4.5f, 8.5f)), "the tick's corner, where it turns");
            Assert.That(Vector2.Distance(tick[2], new Vector2(2f, 6f)), Is.EqualTo(1.7f).Within(1e-4f), "how far the tick's last end moved out");
            Assert.That(runs[1].Points, Is.EqualTo(new[] { new Vector2(0f, 0f), new Vector2(2f, 0f), new Vector2(2f, 2f) }), "the closed square's corners, unmoved");
        }

        /// <summary>The farthest a polyline's chords stray from the curve whose points at even steps they join, measured at a quarter, half and three quarters along each chord.</summary>
        private static float Stray(Vector2[] points, Func<float, Vector2> curve)
        {
            int chords = points.Length - 1;
            float farthest = 0f;
            for (int chord = 0; chord < chords; chord++)
            {
                foreach (float along in new[] { 0.25f, 0.5f, 0.75f })
                {
                    Vector2 onCurve = curve((chord + along) / chords);
                    Vector2 onChord = Vector2.Lerp(points[chord], points[chord + 1], along);
                    farthest = Mathf.Max(farthest, Vector2.Distance(onCurve, onChord));
                }
            }

            return farthest;
        }

        private static Vector2 Quadratic(Vector2 p0, Vector2 p1, Vector2 p2, float t) => ((1f - t) * (1f - t) * p0) + (2f * (1f - t) * t * p1) + (t * t * p2);

        private static Vector2 Cubic(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float u = 1f - t;
            return (u * u * u * p0) + (3f * u * u * t * p1) + (3f * u * t * t * p2) + (t * t * t * p3);
        }

        /// <summary>A sheet that gives every colour property, white, but those named, and nothing of any other kind.</summary>
        private sealed class SheetLacking : ICustomStyle
        {
            private readonly HashSet<string> _lacking;

            public SheetLacking(params string[] lacking) => _lacking = new HashSet<string>(lacking, StringComparer.Ordinal);

            bool ICustomStyle.TryGetValue(CustomStyleProperty<Color> property, out Color value)
            {
                value = Color.white;
                return !_lacking.Contains(property.name);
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
