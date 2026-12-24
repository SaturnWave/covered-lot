using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Grounds;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Shop;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The holes in the stub that lies on one of the Daily Lot's grounds (Q222), as the drawing the user approved has them
    /// (docs/design-q198/pick/shop.html): where so many of them lie, how dark the paper's shadow is in them, and that each shows
    /// the pattern of the ground under it, though the paper lies turned.
    /// </summary>
    [HostileCulture]
    public sealed class DayHolesTests
    {
        /// <summary>How far a measure may lie from the drawing's, whose boxes were read in whole units.</summary>
        private const float Rounding = 0.75f;

        /// <summary>How far past a hole's edge rounding may put a corner.</summary>
        private const float Slack = 0.01f;

        /// <summary>How strong the paper's shadow is in the drawing where no light falls.</summary>
        private const float DrawnShadow = 0.6f;

        /// <summary>The holes of a month on a phone.</summary>
        private static readonly HoleGrid Month = new(count: 30, inARow: 10, hole: 21f, between: 9f, betweenRows: 9f);

        private static readonly Vector2[] Middles = Enumerable.Range(0, Month.Count).Select(Month.MiddleOf).ToArray();

        private static readonly float Radius = Month.Hole / 2f;

        /// <summary>
        /// A phone's yard with its lot, and a stub turned by 1.2 degrees. This one lies across the lot's foot, where every
        /// pattern has several tones under the holes.
        /// </summary>
        private static readonly PatternPlace Yard = new(65f, new LotCells(across: 5, down: 4), new Rect(-9.5f, -11.5f, 344f, 550f));

        private static readonly PaperOnGround Stub = new(new Vector2(17.5f, 225f), new Vector2(Mathf.Cos(1.2f * Mathf.Deg2Rad), -Mathf.Sin(1.2f * Mathf.Deg2Rad)));

        private static readonly LotSkin[] Patterned = { LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass };

        [Test]
        public void A_month_s_holes_stand_in_rows_from_the_upper_left_corner()
        {
            Assert.That((Month.Width, Month.Height), Is.EqualTo((291f, 81f)), "how wide and high they stand on a phone");
            Assert.That(new[] { 0, 9, 10, 29 }.Select(Month.MiddleOf), Is.EqualTo(new[]
            {
                new Vector2(10.5f, 10.5f), new Vector2(280.5f, 10.5f), new Vector2(10.5f, 40.5f), new Vector2(280.5f, 70.5f),
            }), "the middles of the first, the last in its row, the next and the last of all");
        }

        [Test]
        public void The_same_holes_in_less_width_are_smaller_as_a_whole()
        {
            HoleGrid smaller = Month.Scaled(0.5f);

            Assert.That((smaller.Count, smaller.InARow), Is.EqualTo((30, 10)));
            Assert.That((smaller.Width, smaller.Height), Is.EqualTo((145.5f, 40.5f)));
        }

        /// <summary>The room each window leaves them in the drawing, and what it has there: how many stand in a row, and how high all the rows are.</summary>
        [TestCase(100, 291f, 81f, 20, 69f, TestName = "A_hundred_days_on_a_phone")]
        [TestCase(100, 324.5f, 87f, 20, 77f, TestName = "A_hundred_days_in_a_split_window")]
        [TestCase(100, 440f, 75f, 25, 66f, TestName = "A_hundred_days_on_a_tablet_held_upright")]
        [TestCase(100, 291f, 328f, 10, 291f, TestName = "A_hundred_days_on_an_inner_screen_held_upright")]
        [TestCase(100, 329f, 272f, 20, 78f, TestName = "A_hundred_days_on_an_inner_screen_held_sideways")]
        [TestCase(100, 558f, 159f, 20, 133f, TestName = "A_hundred_days_on_a_tablet_held_sideways")]
        [TestCase(365, 288f, 80f, 37, 76f, TestName = "A_year_on_a_phone")]
        [TestCase(365, 324f, 86.8f, 37, 85f, TestName = "A_year_in_a_split_window")]
        [TestCase(365, 428f, 73f, 46, 72f, TestName = "A_year_on_a_tablet_held_upright")]
        [TestCase(365, 291f, 328f, 23, 201f, TestName = "A_year_on_an_inner_screen_held_upright")]
        [TestCase(365, 329f, 272f, 23, 227f, TestName = "A_year_on_an_inner_screen_held_sideways")]
        [TestCase(365, 558f, 159f, 37, 147f, TestName = "A_year_on_a_tablet_held_sideways")]
        public void More_days_stand_smaller_in_the_room_of_a_month(int days, float width, float most, int inARow, float height)
        {
            HoleGrid grid = HoleGrid.OfMany(days, width, most);

            Assert.That((grid.Count, grid.InARow), Is.EqualTo((days, inARow)));
            Assert.That(grid.Width, Is.EqualTo(width).Within(Slack), "how wide a row is");
            Assert.That(grid.Height, Is.EqualTo(height).Within(Rounding), "how high the rows are");
        }

        [Test]
        public void In_less_room_than_any_window_has_the_smallest_holes_stand_past_it()
        {
            Assert.That(HoleGrid.OfMany(365, 291f, most: 1f).InARow, Is.EqualTo(46));
            Assert.That(() => HoleGrid.OfMany(31, 291f, 81f), Throws.InstanceOf<ArgumentOutOfRangeException>(), "a number of days that gives no ground");
        }

        /// <summary>
        /// The drawing blurs the paper with its holes; the game works the strength out for a square as large as the hole. Down
        /// the middle of a hole, at -0.95, -0.5, 0, 0.5 and 0.95 of its radius, the two lie within a twenty-fifth of each other,
        /// for the smallest holes that have the shade and the largest.
        /// </summary>
        [TestCase(11f, new[] { 0.55f, 0.52f, 0.45f, 0.40f, 0.38f })]
        [TestCase(16.5f, new[] { 0.54f, 0.45f, 0.31f, 0.22f, 0.23f })]
        [TestCase(18f, new[] { 0.54f, 0.43f, 0.27f, 0.18f, 0.20f })]
        [TestCase(22f, new[] { 0.53f, 0.39f, 0.18f, 0.09f, 0.16f })]
        [TestCase(31f, new[] { 0.52f, 0.27f, 0.05f, 0.02f, 0.12f })]
        public void The_paper_s_shadow_is_as_dark_in_a_hole_as_the_drawing_s(float radius, float[] drawn)
        {
            float[] strength = new[] { -0.95f, -0.5f, 0f, 0.5f, 0.95f }
                .Select(share => DrawnShadow * HoleShade.StrengthAt(new Vector2(0f, share * radius), radius, PaperCut.OnAGround))
                .ToArray();

            Assert.That(strength, Is.EqualTo(drawn).Within(0.04f));
        }

        [Test]
        public void Each_hole_shows_the_pattern_of_the_ground_under_it([ValueSource(nameof(Patterned))] LotSkin skin)
        {
            GroundPattern ground = GroundPatterns.Of(skin, Yard);
            GroundPattern seen = PatternThroughHoles.Of(ground, Middles, Radius, Stub);

            var tones = new HashSet<int>();
            var wrong = new List<string>();
            foreach (Vector2 point in PointsInTheHoles())
            {
                // On the edge between two tones rounding decides which of them a point has.
                int under = ToneAt(ground, Stub.ToTheGround(point));
                if (Beside(point).All(near => ToneAt(ground, Stub.ToTheGround(near)) == under))
                {
                    tones.Add(under);
                    int shown = ToneAt(seen, point);
                    if (shown != under)
                    {
                        wrong.Add(point + " shows " + shown + " over " + under);
                    }
                }
            }

            Assert.That(tones.Count, Is.GreaterThan(1), "the tones the holes lie over");
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void Nothing_shows_past_a_hole_s_edge([ValueSource(nameof(Patterned))] LotSkin skin)
        {
            IEnumerable<Vector2> corners = PatternThroughHoles.Of(GroundPatterns.Of(skin, Yard), Middles, Radius, Stub).Layers.SelectMany(OutlinesOf).SelectMany(outline => outline);

            Assert.That(corners.Where(corner => Middles.Min(middle => Vector2.Distance(middle, corner)) > Radius + Slack), Is.Empty);
        }

        /// <summary>A shape with no mesh would be left to Painter2D, whose fills let single pixels of the ground through (Q178).</summary>
        [Test]
        public void What_a_hole_shows_has_a_mesh([ValueSource(nameof(Patterned))] LotSkin skin)
        {
            var mesh = new FillMesh();
            IEnumerable<Vector2[]> shapes = PatternThroughHoles.Of(GroundPatterns.Of(skin, Yard), Middles, Radius, Stub).Layers.OfType<PatternLayer.Polygons>().SelectMany(layer => layer.Shapes);

            Assert.That(shapes.Where(shape => !mesh.Build(shape, shape.Length, Vector2.zero, Color.white)).Select(shape => shape[0]), Is.Empty, "the first corners of the shapes left to Painter2D");
        }

        [Test]
        public void A_paper_without_holes_shows_nothing()
        {
            GroundPattern seen = PatternThroughHoles.Of(GroundPatterns.Of(LotSkin.Cobble, Yard), Array.Empty<Vector2>(), Radius, Stub);

            Assert.That(seen.Layers.SelectMany(OutlinesOf), Is.Empty);
        }

        [Test]
        public void A_point_of_the_paper_is_found_again_from_the_ground()
        {
            var point = new Vector2(120f, 33f);

            Vector2 back = Stub.ToThePaper(Stub.ToTheGround(point));

            Assert.That(Vector2.Distance(back, point), Is.LessThan(Slack));
            Assert.That(Stub.ToTheGround(new Vector2(100f, 0f)).y, Is.LessThan(Stub.ToTheGround(Vector2.zero).y), "the right end of the turned stub, which lies higher than its left one");
        }

        /// <summary>Points on a lattice in every hole, none at its very edge.</summary>
        private static IEnumerable<Vector2> PointsInTheHoles() =>
            from middle in Middles
            from across in Enumerable.Range(-2, 5)
            from down in Enumerable.Range(-2, 5)
            let away = new Vector2(across, down) * (Radius / 2.4f)
            where away.magnitude < 0.9f * Radius
            select middle + away;

        private static IEnumerable<Vector2> Beside(Vector2 point) =>
            new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }.Select(way => point + (0.05f * way));

        /// <summary>The tone drawn last at this point, or one before the first where only the ground's top shows.</summary>
        private static int ToneAt(GroundPattern pattern, Vector2 point) =>
            pattern.Layers.Where(layer => OutlinesOf(layer).Any(outline => Holds(outline, point))).Select(layer => layer.Tone).DefaultIfEmpty(-1).Last();

        /// <summary>The outlines of what a layer covers; an area's are those of its triangles, as it may have holes.</summary>
        private static IEnumerable<Vector2[]> OutlinesOf(PatternLayer layer) => layer switch
        {
            PatternLayer.Polygons polygons => polygons.Shapes,
            PatternLayer.Ribbons ribbons => ribbons.Outlines,
            PatternLayer.Lines lines => lines.Outlines,
            PatternLayer.Area area => Enumerable.Range(0, area.Triangles.Count / 3).Select(index => Enumerable.Range(3 * index, 3).Select(corner => area.Corners[area.Triangles[corner]]).ToArray()),
            _ => throw new AssertionException("No outlines are known for this layer."),
        };

        private static bool Holds(Vector2[] outline, Vector2 point)
        {
            bool holds = false;
            for (int index = 0, before = outline.Length - 1; index < outline.Length; before = index++)
            {
                Vector2 one = outline[index];
                Vector2 other = outline[before];
                if (one.y > point.y != other.y > point.y && point.x < one.x + ((other.x - one.x) * (point.y - one.y) / (other.y - one.y)))
                {
                    holds = !holds;
                }
            }

            return holds;
        }
    }
}
