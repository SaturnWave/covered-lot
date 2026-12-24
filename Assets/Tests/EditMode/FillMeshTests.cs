using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The polygon fill's mesh (<see cref="FillMesh"/>, Q178). Painter2D's fill cut some triangles at the middle of a side
    /// the triangle across it kept whole, and the GPU left a pixel out here and there along such a side. The mesh's
    /// triangles tile the polygon, every side two of them share running whole between them; each side on the outline is
    /// smoothed with Painter2D's arc vertices and has Painter2D's fringe outside it, by a triangle that fades no pixel past
    /// an inner corner and, across a curved stroke, reaches in across it; and the colour is rounded as Painter2D rounds it.
    /// A polygon whose mesh would need more vertices than Unity allocates for one is left to Painter2D. Checked on every
    /// kind of polygon the game fills: the noses, the plates, the flag, the star and each outline of the LOT plate's
    /// letters, its T also cut by the plate's nose; and on C's of a half ring, curved strokes like the O's.
    /// </summary>
    [HostileCulture]
    public sealed class FillMeshTests
    {
        /// <summary>How far a letter's chords stray from its curves at most, as the LOT plate cuts them.</summary>
        private const float ChordTolerance = 0.02f;

        /// <summary>How far past an end of its side, in sides, a smoothed triangle's inner point may lie, as rounding leaves it.</summary>
        private const float AlongSlack = 1e-3f;

        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly FieldInfo CircleField = typeof(Vertex).GetField("circle", InstanceFields)!;
        private static readonly FieldInfo FlagsField = typeof(Vertex).GetField("flags", InstanceFields)!;
        private static readonly Color Ink = new(0.2f, 0.4f, 0.6f, 1f);

        /// <summary>What the shader makes of a vertex: plain, or an arc vertex on the outline, at an inner point, or out on a fringe.</summary>
        private enum Mark
        {
            Plain,
            Edge,
            Apex,
            Fringe,
        }

        public static IEnumerable<TestCaseData> GameShapes()
        {
            foreach (Facing facing in new[] { Facing.North, Facing.East, Facing.South, Facing.West })
            {
                var nose = new Vector2[6];
                Shapes.Nose(nose, 40f, 20f, facing, 6f);
                yield return new TestCaseData("a nose facing " + facing, nose);
            }

            var octagon = new Vector2[8];
            Shapes.Octagon(octagon, 3.25f, 4.5f, 120f, 44f, 8f);
            yield return new TestCaseData("a plate", octagon);
            var squareBottomed = new Vector2[8];
            PlateOutline.SquareAtTheFoot(8).Write(squareBottomed, new Rect(0f, 0f, 120f, 44f));
            yield return new TestCaseData("a plate with square bottom corners, which it repeats", squareBottomed);
            var nosed = new Vector2[8];
            PlateOutline.WithANose(chamfer: 6, nose: 16).Write(nosed, new Rect(0f, 0f, 54f, 46f));
            yield return new TestCaseData("a plate with a nose", nosed);
            yield return new TestCaseData("the rail's flag", new[] { new Vector2(1.5f, -13f), new Vector2(34f, -13f), new Vector2(29f, -5.5f), new Vector2(34f, 2f), new Vector2(1.5f, 2f) });
            yield return new TestCaseData("the star", Shapes.Contours(Icons.PathOf(Icon.Star), Vector2.zero, 2f, ChordTolerance)[0]);
            const float scale = (float)LotWord.Size / LotWord.EmUnits;
            for (int letter = 0; letter < LotWord.Letters.Count; letter++)
            {
                List<Vector2[]> outlines = Shapes.Contours(LotWord.Letters[letter], new Vector2(LotWord.Origins[letter] * scale, 40f), scale, ChordTolerance);
                for (int outline = 0; outline < outlines.Count; outline++)
                {
                    yield return new TestCaseData(string.Format(CultureInfo.InvariantCulture, "LOT's letter {0}, outline {1}", letter + 1, outline + 1), outlines[outline]);
                }
            }

            yield return new TestCaseData("LOT's T cut by the plate's nose", NoseCutT());
        }

        /// <summary>
        /// C's of a half ring 10 units thick and two arms, its outer and inner half circles cut into as many chords, or the
        /// inner one into four times as many, which joins each outer corner to several inner ones, or a quarter as many.
        /// </summary>
        public static IEnumerable<TestCaseData> CurvedShapes()
        {
            yield return new TestCaseData("a C whose half circles have 48 chords each", HalfRingC(48, 48));
            yield return new TestCaseData("a C whose inner half circle has 48 chords, its outer one 12", HalfRingC(12, 48));
            yield return new TestCaseData("a C whose inner half circle has 12 chords, its outer one 48", HalfRingC(48, 12));
        }

        [Test]
        public void This_Unity_lets_vertices_be_marked_as_arcs_as_Painter2D_marks_them()
        {
            Assert.That(ArcVertices.OnThisUnity.TryGet(out ArcVertices arcs), Is.True, "whether this Unity's Vertex has the flags and circle to mark arcs with");

            Assert.That(Circle(arcs.Edge), Is.EqualTo(new Vector4(0f, 1f, -9999.9f, -9999.9f)), "an edge vertex's circle");
            Assert.That(Circle(arcs.Apex), Is.EqualTo(new Vector4(0f, 0f, -9999.9f, -9999.9f)), "an inner point's circle");
            Assert.That(Circle(arcs.Fringe), Is.EqualTo(new Vector4(1f, 2f, -9999.9f, -9999.9f)), "a fringe vertex's circle");
            Assert.That(new[] { arcs.Edge, arcs.Apex, arcs.Fringe }.Select(Flags), Is.All.EqualTo(new Color32(0, 0, 1, 0)), "the vertices' flags, marked as arcs");
        }

        /// <summary>
        /// The triangles inside the polygon turn clockwise and cover its area; every side of one either lies on the outline
        /// or is a side of exactly one other, run the other way, end to end: no triangle's corner lies along another's side,
        /// where the GPU could leave a pixel out between them.
        /// </summary>
        [TestCaseSource(nameof(GameShapes))]
        [TestCaseSource(nameof(CurvedShapes))]
        public void The_triangles_tile_the_polygon_and_every_side_two_share_runs_whole_between_them(string shape, Vector2[] polygon)
        {
            FillMesh mesh = Build(polygon);

            List<int[]> inside = Triangles(mesh).Where(triangle => triangle.All(corner => MarkOf(mesh, corner) != Mark.Fringe)).ToList();
            List<(Vector2 From, Vector2 To)> outline = OutlineSides(mesh, inside);

            Assert.That(inside.All(triangle => TwiceArea(mesh, triangle) > 0f), Is.True, shape + ": whether every triangle turns clockwise on the screen");
            Assert.That(inside.Sum(triangle => TwiceArea(mesh, triangle)) / 2f, Is.EqualTo(Mathf.Abs(Shapes.SignedArea(polygon, polygon.Length))).Within(0.01f).Percent, shape + ": the area the triangles cover");
            Assert.That(outline.Where(side => !LiesOnOutline(polygon, (side.From + side.To) / 2f)).Select(Describe), Is.Empty, shape + ": the sides no other triangle shares that do not lie on the outline");
            Assert.That(outline.Sum(side => (side.To - side.From).magnitude), Is.EqualTo(Perimeter(polygon)).Within(0.01f).Percent, shape + ": the length of the outline's sides");
        }

        /// <summary>
        /// Each triangle inside is plain, or smoothed along a side on the outline: that side's ends marked as on the outline,
        /// its third corner as an inner point. Every side on the outline is smoothed so, and has a fringe of two triangles
        /// outside it, the side moved out by <see cref="FillMesh.FringeReach"/>.
        /// </summary>
        [TestCaseSource(nameof(GameShapes))]
        [TestCaseSource(nameof(CurvedShapes))]
        public void Every_side_on_the_outline_is_smoothed_and_has_a_fringe_outside_it(string shape, Vector2[] polygon)
        {
            FillMesh mesh = Build(polygon);

            List<int[]> triangles = Triangles(mesh).ToList();
            List<int[]> inside = triangles.Where(triangle => triangle.All(corner => MarkOf(mesh, corner) != Mark.Fringe)).ToList();
            List<int[]> fringes = triangles.Except(inside).ToList();
            List<(Vector2 From, Vector2 To)> outline = OutlineSides(mesh, inside);
            List<int[]> smoothed = inside.Where(triangle => triangle.Any(corner => MarkOf(mesh, corner) != Mark.Plain)).ToList();
            var smoothedSides = new HashSet<(Vector2, Vector2)>(smoothed.Select(triangle => EdgeSide(mesh, triangle)));
            float perimeter = outline.Sum(side => (side.To - side.From).magnitude);

            Assert.That(smoothed.Where(triangle => !IsSmoothedAlongOneSide(mesh, triangle)).Select(triangle => Describe(mesh, triangle)), Is.Empty, shape + ": the smoothed triangles not marked as on the outline at a side's ends and inner at their third corner");
            Assert.That(outline.Where(side => !smoothedSides.Contains(side)).Select(Describe), Is.Empty, shape + ": the sides on the outline no triangle is smoothed along");
            Assert.That(fringes.Count, Is.EqualTo(2 * outline.Count), shape + ": the fringe's triangles, two for each side on the outline");
            Assert.That(fringes.All(triangle => TwiceArea(mesh, triangle) > 0f), Is.True, shape + ": whether every fringe triangle turns clockwise on the screen");
            Assert.That(fringes.Sum(triangle => TwiceArea(mesh, triangle)) / 2f, Is.EqualTo(perimeter * FillMesh.FringeReach).Within(0.01f).Percent, shape + ": the fringe's area, the outline's length by the fringe's reach");
        }

        /// <summary>
        /// The shader fades a smoothed triangle's pixels by how near they lie to the line along its side on the outline. Past
        /// an inner corner, as an L's inside corner, that line runs on into the shape, so no triangle is smoothed from an inner
        /// point that lies past an end of its side that is an inner corner: it would fade pixels well inside the shape, as it
        /// faded one in the C of Q177's lettered title, three pixels in from its curve.
        /// </summary>
        [TestCaseSource(nameof(GameShapes))]
        [TestCaseSource(nameof(CurvedShapes))]
        public void No_triangle_is_smoothed_from_a_point_past_an_inner_corner(string shape, Vector2[] polygon)
        {
            FillMesh mesh = Build(polygon);
            HashSet<Vector2> innerCorners = InnerCorners(polygon);

            var reaching = new List<string>();
            foreach (int[] triangle in Triangles(mesh).Where(triangle => IsSmoothedAlongOneSide(mesh, triangle)))
            {
                (Vector2 from, Vector2 to) = EdgeSide(mesh, triangle);
                float along = Vector2.Dot(InnerPoint(mesh, triangle) - from, to - from) / (to - from).sqrMagnitude;
                if ((along > 1f + AlongSlack && innerCorners.Contains(to)) || (along < -AlongSlack && innerCorners.Contains(from)))
                {
                    reaching.Add(Describe(mesh, triangle) + string.Format(CultureInfo.InvariantCulture, ", {0:F2} of the way along", along));
                }
            }

            Assert.That(reaching, Is.Empty, shape + ": the triangles smoothed from a point past an inner corner");
        }

        /// <summary>
        /// A C's stroke is cut across, not along: each triangle smoothed along a side reaches at least half a unit in from the
        /// side's line, so it fades the pixels next to the side as a sliver along the curve, from a corner far round it,
        /// would not.
        /// </summary>
        [TestCaseSource(nameof(CurvedShapes))]
        public void A_curved_stroke_is_smoothed_from_at_least_half_a_unit_in_along_every_side(string shape, Vector2[] polygon)
        {
            FillMesh mesh = Build(polygon);

            var shallow = new List<string>();
            foreach (int[] triangle in Triangles(mesh).Where(triangle => IsSmoothedAlongOneSide(mesh, triangle)))
            {
                (Vector2 from, Vector2 to) = EdgeSide(mesh, triangle);
                Vector2 side = to - from;
                Vector2 inward = InnerPoint(mesh, triangle) - from;
                float depth = ((side.x * inward.y) - (side.y * inward.x)) / side.magnitude;
                if (depth < 0.5f)
                {
                    shallow.Add(Describe(mesh, triangle) + string.Format(CultureInfo.InvariantCulture, ", {0:F3} in", depth));
                }
            }

            Assert.That(shallow, Is.Empty, shape + ": the smoothed triangles that reach less than half a unit in");
        }

        /// <summary>
        /// Painter2D, filling in these colours on Unity 6000.3, set 3, 179, 129 and 71: 2.5, 178.5 (0.7 as a float, times
        /// 255) and 128.5 rounded up. Unity's own conversion to Color32 rounds a half to the even byte: 2, 178 and 128.
        /// </summary>
        [Test]
        public void The_colour_is_rounded_as_Painter2D_rounds_it_a_half_up()
        {
            var mesh = new FillMesh();

            bool built = mesh.Build(Square(10f), 4, Vector2.zero, new Color(2.5f / 255f, 0.7f, 128.5f / 255f, 0.28f));

            Assert.That(built, Is.True, "whether the mesh was built");
            Assert.That(mesh.Vertices.Select(vertex => vertex.tint).Distinct(), Is.EqualTo(new[] { new Color32(3, 179, 129, 71) }), "the vertices' colours");
        }

        /// <summary>A plate whose bottom corners repeat, or an outline run the other way round, fills as the plain outline does.</summary>
        [Test]
        public void A_repeated_corner_or_an_outline_run_the_other_way_round_fills_the_same()
        {
            var squareBottomed = new Vector2[8];
            PlateOutline.SquareAtTheFoot(6).Write(squareBottomed, new Rect(0f, 0f, 40f, 20f));
            Vector2[] plain = { new(6f, 0f), new(34f, 0f), new(40f, 6f), new(40f, 20f), new(0f, 20f), new(0f, 6f) };

            FillMesh repeated = Build(squareBottomed);
            List<Vector3> repeatedPositions = repeated.Vertices.Select(vertex => vertex.position).ToList();
            List<int> repeatedIndices = repeated.Indices.Select(index => (int)index).ToList();
            FillMesh reversed = Build(plain.Reverse().ToArray());
            List<Vector3> reversedPositions = reversed.Vertices.Select(vertex => vertex.position).ToList();
            FillMesh forward = Build(plain);

            Assert.That(repeatedPositions, Is.EqualTo(forward.Vertices.Select(vertex => vertex.position)), "the repeated plate's vertices");
            Assert.That(repeatedIndices, Is.EqualTo(forward.Indices.Select(index => (int)index)), "the repeated plate's triangles");
            Assert.That(reversedPositions, Is.EqualTo(forward.Vertices.Select(vertex => vertex.position)), "the reversed outline's vertices");
            Assert.That(reversed.Indices.Select(index => (int)index), Is.EqualTo(forward.Indices.Select(index => (int)index)), "the reversed outline's triangles");
            Assert.That(Triangles(forward).All(triangle => TwiceArea(forward, triangle) > 0f), Is.True, "whether every triangle turns clockwise on the screen");
        }

        [Test]
        public void An_outline_with_no_area_builds_nothing()
        {
            var mesh = new FillMesh();
            Vector2[] line = { new(0f, 0f), new(5f, 5f), new(10f, 10f) };

            bool built = mesh.Build(line, line.Length, Vector2.zero, Ink);

            Assert.That(built, Is.True, "whether the build went through");
            Assert.That(mesh.Vertices, Is.Empty, "the vertices");
            Assert.That(mesh.Indices, Is.Empty, "the indices");
        }

        /// <summary>
        /// MeshGenerationContext.Allocate throws for more than 0xFFFF vertices, Unity 6000.3's UIRenderDevice.maxVerticesPerPage.
        /// A convex polygon's fan takes three vertices a corner, one on the outline and two out on the fringe of the side
        /// after it, and one inside: 21844 corners take 65533.
        /// </summary>
        [Test]
        public void A_mesh_of_no_more_vertices_than_Unity_allocates_for_one_is_built()
        {
            FillMesh mesh = Build(ConvexOnWholeUnits(21844));

            Assert.That(mesh.Vertices.Count, Is.EqualTo(65533), "the vertices, three a corner and one inside");
        }

        /// <summary>21845 corners would take 65536 vertices, one more than Unity allocates for a mesh, so Painter2D fills them.</summary>
        [Test]
        public void A_mesh_of_more_vertices_than_Unity_allocates_for_one_is_not_built()
        {
            var mesh = new FillMesh();
            Vector2[] polygon = ConvexOnWholeUnits(21845);

            bool built = mesh.Build(polygon, polygon.Length, Vector2.zero, Ink);

            Assert.That(built, Is.False, "whether the mesh was built, not left to Painter2D");
            Assert.That(mesh.Vertices, Is.Empty, "the vertices");
            Assert.That(mesh.Indices, Is.Empty, "the indices");
        }

        /// <summary>
        /// A ribbon is cut across from side to side, a triangle to each part of a side between two corners: they cover it
        /// whole, each is smoothed along its part, over the part alone where an inner corner ends it, and has its fringe, and
        /// the ribbon's two ends, which taper to nothing, have none.
        /// </summary>
        [Test]
        public void A_ribbon_is_cut_across_and_smoothed_along_its_two_sides([Values] bool runsTheOtherWay)
        {
            const int Places = 12;
            Vector2[] ribbon = AlongAWave(Places, halfWidth: 3f);
            var mesh = new FillMesh();

            bool built = mesh.BuildRibbon(runsTheOtherWay ? ribbon.Reverse().ToArray() : ribbon, new Vector2(5f, -7f), Ink);

            Assert.That(built, Is.True, "whether the mesh was built, not left to Painter2D");
            List<int[]> triangles = Triangles(mesh).ToList();
            List<int[]> inside = triangles.Where(triangle => triangle.All(corner => MarkOf(mesh, corner) != Mark.Fringe)).ToList();
            Vector2[] moved = ribbon.Select(corner => corner + new Vector2(5f, -7f)).ToArray();
            List<(Vector2 From, Vector2 To)> outline = OutlineSides(mesh, inside);
            List<int[]> smoothed = inside.Where(triangle => IsSmoothedAlongOneSide(mesh, triangle)).ToList();
            Assert.That(smoothed.Count, Is.EqualTo(2 * (Places - 1)), "the triangles smoothed along a side, one for each part of the two");
            Assert.That(inside.Except(smoothed).All(triangle => triangle.All(corner => MarkOf(mesh, corner) == Mark.Plain)), Is.True, "whether the others are plain");
            Assert.That(triangles.All(triangle => TwiceArea(mesh, triangle) > 0f), Is.True, "whether every triangle turns clockwise on the screen");
            Assert.That(inside.Sum(triangle => TwiceArea(mesh, triangle)) / 2f, Is.EqualTo(Mathf.Abs(Shapes.SignedArea(ribbon, ribbon.Length))).Within(0.01f).Percent, "the area the triangles cover");
            Assert.That(outline.Where(side => !LiesOnOutline(moved, (side.From + side.To) / 2f)).Select(Describe), Is.Empty, "the sides no other triangle shares that do not lie on the outline");
            Assert.That(triangles.Count - inside.Count, Is.EqualTo(2 * 2 * (Places - 1)), "the fringe's triangles, two for each part of the two sides");
        }

        /// <summary>Where a ribbon turns so sharply that its inner side runs back, the triangle that would lie upside down is left out.</summary>
        [Test]
        public void Where_a_ribbon_folds_no_triangle_lies_upside_down()
        {
            Vector2[] ribbon =
            {
                new(0f, 0f), new(10f, 0f), new(14f, 5f), new(10f, 10f), new(0f, 10f),
                new(0f, 6f), new(7f, 6f), new(4f, 5f), new(7f, 4f), new(0f, 4f),
            };
            var mesh = new FillMesh();

            bool built = mesh.BuildRibbon(ribbon, Vector2.zero, Ink);

            Assert.That(built, Is.True, "whether the mesh was built, not left to Painter2D");
            Assert.That(Triangles(mesh).Where(triangle => !(TwiceArea(mesh, triangle) > 0f)).Select(triangle => Describe(mesh, triangle)), Is.Empty, "the triangles that lie upside down");
            Assert.That(mesh.Indices, Is.Not.Empty, "the triangles");
        }

        /// <summary>The outline of a ribbon that runs along a wave: along its upper side, and back along the lower one.</summary>
        private static Vector2[] AlongAWave(int places, float halfWidth)
        {
            Vector2 Middle(int place) => new(place * 10f, 12f * Mathf.Sin(place * 0.8f));
            Vector2[] upper = Enumerable.Range(0, places).Select(place => Middle(place) - new Vector2(0f, halfWidth)).ToArray();
            IEnumerable<Vector2> lower = Enumerable.Range(0, places).Select(place => Middle(place) + new Vector2(0f, halfWidth));
            return upper.Concat(lower.Reverse()).ToArray();
        }

        private static FillMesh Build(Vector2[] polygon)
        {
            var mesh = new FillMesh();
            Assert.That(mesh.Build(polygon, polygon.Length, Vector2.zero, Ink), Is.True, "whether the mesh was built, not left to Painter2D");
            return mesh;
        }

        /// <summary>LOT's T with its right arm cut along the nose of a plate that ends just short of it, as the title cuts it.</summary>
        private static Vector2[] NoseCutT()
        {
            const float scale = (float)LotWord.Size / LotWord.EmUnits;
            int t = LotWord.Letters.Count - 1;
            Vector2[] letter = Shapes.Contours(LotWord.Letters[t], new Vector2(LotWord.Origins[t] * scale, 40f), scale, ChordTolerance)[0];
            float right = letter.Max(point => point.x);
            float top = letter.Min(point => point.y) - 6f;
            float bottom = letter.Max(point => point.y) + 6f;
            var plate = new Vector2[6];
            Shapes.Nose(plate, right - 1f, bottom - top, Facing.East, 12f);
            var centre = new Vector2((right - 1f) / 2f, (top + bottom) / 2f);
            for (int corner = 0; corner < plate.Length; corner++)
            {
                plate[corner] += centre;
            }

            return Shapes.ClipToConvex(letter, plate, plate.Length);
        }

        private static Vector2[] Square(float side) => new[] { new Vector2(0f, 0f), new Vector2(side, 0f), new Vector2(side, side), new Vector2(0f, side) };

        /// <summary>
        /// A convex polygon of the given number of corners on whole units, each side running its own way, so that no corner
        /// lies on the line between its neighbours however many there are, and every corner and step is exact as a float. Its
        /// sides are the shortest whole steps (<see cref="ShortestSteps"/>), each with its opposite, in turn by angle, so they
        /// close; for an odd number, two of the longest are taken as one step, their sum, which their opposites still close.
        /// </summary>
        private static Vector2[] ConvexOnWholeUnits(int corners)
        {
            List<Vector2Int> steps = ShortestSteps((corners + 1) / 2);
            List<Vector2Int> sides = steps.Select(step => new Vector2Int(-step.x, -step.y)).ToList();
            if (corners % 2 == 1)
            {
                JoinTwoLongest(steps);
            }

            sides.AddRange(steps);
            var polygon = new Vector2[sides.Count];
            Vector2Int at = Vector2Int.zero;
            int corner = 0;
            foreach (Vector2Int side in sides.OrderBy(Angle))
            {
                polygon[corner++] = at;
                at += side;
            }

            return polygon;
        }

        /// <summary>
        /// The given number of whole steps up from the x axis, or along it to the right, whose x and y have no common factor,
        /// so that no two run the same way: the smallest |x| + y first, then by angle.
        /// </summary>
        private static List<Vector2Int> ShortestSteps(int count)
        {
            for (int reach = 1; ; reach++)
            {
                var steps = new List<Vector2Int>();
                for (int y = 0; y <= reach; y++)
                {
                    for (int x = y - reach; x <= reach - y; x++)
                    {
                        if ((y > 0 || x > 0) && CommonFactor(x, y) == 1)
                        {
                            steps.Add(new Vector2Int(x, y));
                        }
                    }
                }

                if (steps.Count >= count)
                {
                    return steps.OrderBy(step => Mathf.Abs(step.x) + step.y).ThenBy(Angle).Take(count).ToList();
                }
            }
        }

        /// <summary>
        /// Takes two of the longest steps as one, their sum: going back from the last, the first two whose sum has no common
        /// factor and is no step already.
        /// </summary>
        private static void JoinTwoLongest(List<Vector2Int> steps)
        {
            for (int last = steps.Count - 1; last > 0; last--)
            {
                for (int other = last - 1; other >= 0; other--)
                {
                    var joined = new Vector2Int(steps[last].x + steps[other].x, steps[last].y + steps[other].y);
                    if (CommonFactor(joined.x, joined.y) == 1 && !steps.Contains(joined))
                    {
                        steps.RemoveAt(last);
                        steps.RemoveAt(other);
                        steps.Add(joined);
                        return;
                    }
                }
            }

            Assert.Fail("no two steps join into a step of their own");
        }

        private static double Angle(Vector2Int step) => System.Math.Atan2(step.y, step.x);

        /// <summary>The greatest common factor of two whole numbers, by Euclid's algorithm: that of n and 0 is |n|.</summary>
        private static int CommonFactor(int a, int b)
        {
            int factor = Mathf.Abs(a);
            int remainder = Mathf.Abs(b);
            while (remainder != 0)
            {
                (factor, remainder) = (remainder, factor % remainder);
            }

            return factor;
        }

        /// <summary>
        /// A C of a half ring round the origin, 20 units out and 10 in, opening east, its arms running on 20 units east, its
        /// outer and inner half circles cut into the given numbers of chords.
        /// </summary>
        private static Vector2[] HalfRingC(int outerChords, int innerChords)
        {
            const float outer = 20f;
            const float inner = 10f;
            const float arm = 20f;
            var outline = new List<Vector2> { new(arm, -outer) };
            for (int step = 0; step <= outerChords; step++)
            {
                float angle = Mathf.PI * step / outerChords;
                outline.Add(new Vector2(-outer * Mathf.Sin(angle), -outer * Mathf.Cos(angle)));
            }

            outline.Add(new Vector2(arm, outer));
            outline.Add(new Vector2(arm, inner));
            for (int step = 0; step <= innerChords; step++)
            {
                float angle = Mathf.PI * step / innerChords;
                outline.Add(new Vector2(-inner * Mathf.Sin(angle), inner * Mathf.Cos(angle)));
            }

            outline.Add(new Vector2(arm, -inner));
            return outline.ToArray();
        }

        /// <summary>The polygon's inner corners, as an L's inside corner: where its outline, run clockwise on the screen, turns anticlockwise.</summary>
        private static HashSet<Vector2> InnerCorners(Vector2[] polygon)
        {
            List<Vector2> corners = polygon.Where((corner, index) => corner != polygon[(index + 1) % polygon.Length]).ToList();
            float clockwise = Mathf.Sign(Shapes.SignedArea(polygon, polygon.Length));
            var inner = new HashSet<Vector2>();
            for (int index = 0; index < corners.Count; index++)
            {
                Vector2 into = corners[index] - corners[(index + corners.Count - 1) % corners.Count];
                Vector2 onward = corners[(index + 1) % corners.Count] - corners[index];
                if (clockwise * ((into.x * onward.y) - (into.y * onward.x)) < 0f)
                {
                    inner.Add(corners[index]);
                }
            }

            return inner;
        }

        /// <summary>A smoothed triangle's corner marked as its inner point.</summary>
        private static Vector2 InnerPoint(FillMesh mesh, int[] triangle) => At(mesh, triangle.First(corner => MarkOf(mesh, corner) == Mark.Apex));

        private static IEnumerable<int[]> Triangles(FillMesh mesh)
        {
            for (int index = 0; index + 2 < mesh.Indices.Count; index += 3)
            {
                yield return new int[] { mesh.Indices[index], mesh.Indices[index + 1], mesh.Indices[index + 2] };
            }
        }

        /// <summary>The sides of the triangles inside that no other of them runs the other way: those on the outline, if the triangles tile it.</summary>
        private static List<(Vector2 From, Vector2 To)> OutlineSides(FillMesh mesh, List<int[]> inside)
        {
            var sides = new List<(Vector2 From, Vector2 To)>();
            foreach (int[] triangle in inside)
            {
                for (int corner = 0; corner < 3; corner++)
                {
                    sides.Add((At(mesh, triangle[corner]), At(mesh, triangle[(corner + 1) % 3])));
                }
            }

            Assert.That(sides.GroupBy(side => side).Where(group => group.Count() > 1).Select(group => Describe(group.Key)), Is.Empty, "the sides two triangles run the same way, which overlap");
            var all = new HashSet<(Vector2, Vector2)>(sides);
            return sides.Where(side => !all.Contains((side.To, side.From))).ToList();
        }

        private static bool IsSmoothedAlongOneSide(FillMesh mesh, int[] triangle)
        {
            Mark[] marks = triangle.Select(corner => MarkOf(mesh, corner)).ToArray();
            return marks.Count(mark => mark == Mark.Edge) == 2 && marks.Count(mark => mark == Mark.Apex) == 1;
        }

        /// <summary>A smoothed triangle's side between its two corners marked as on the outline, in the triangle's turn.</summary>
        private static (Vector2, Vector2) EdgeSide(FillMesh mesh, int[] triangle)
        {
            for (int corner = 0; corner < 3; corner++)
            {
                int next = triangle[(corner + 1) % 3];
                if (MarkOf(mesh, triangle[corner]) == Mark.Edge && MarkOf(mesh, next) == Mark.Edge)
                {
                    return (At(mesh, triangle[corner]), At(mesh, next));
                }
            }

            return (Vector2.zero, Vector2.zero);
        }

        private static Mark MarkOf(FillMesh mesh, int index)
        {
            Vertex vertex = mesh.Vertices[index];
            if (Flags(vertex).b == 0)
            {
                return Mark.Plain;
            }

            Vector4 circle = Circle(vertex);
            return circle.x > 0.5f ? Mark.Fringe : circle.y > 0.5f ? Mark.Edge : Mark.Apex;
        }

        private static Vector4 Circle(Vertex vertex) => (Vector4)CircleField.GetValue(vertex);

        private static Color32 Flags(Vertex vertex) => (Color32)FlagsField.GetValue(vertex);

        private static Vector2 At(FillMesh mesh, int index) => mesh.Vertices[index].position;

        /// <summary>Twice the triangle's area, positive when its corners run clockwise on the screen, whose y runs down.</summary>
        private static float TwiceArea(FillMesh mesh, int[] triangle)
        {
            Vector2 b = At(mesh, triangle[1]) - At(mesh, triangle[0]);
            Vector2 c = At(mesh, triangle[2]) - At(mesh, triangle[0]);
            return (b.x * c.y) - (b.y * c.x);
        }

        /// <summary>Whether a point lies on one of the polygon's sides, to within a ten-thousandth of a unit.</summary>
        private static bool LiesOnOutline(Vector2[] polygon, Vector2 point)
        {
            for (int index = 0; index < polygon.Length; index++)
            {
                Vector2 from = polygon[index];
                Vector2 along = polygon[(index + 1) % polygon.Length] - from;
                float t = along.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, along) / along.sqrMagnitude) : 0f;
                if ((from + (along * t) - point).magnitude <= 1e-4f)
                {
                    return true;
                }
            }

            return false;
        }

        private static float Perimeter(Vector2[] polygon)
        {
            float length = 0f;
            for (int index = 0; index < polygon.Length; index++)
            {
                length += (polygon[(index + 1) % polygon.Length] - polygon[index]).magnitude;
            }

            return length;
        }

        private static string Describe((Vector2 From, Vector2 To) side) =>
            side.From.ToString("F3", CultureInfo.InvariantCulture) + " to " + side.To.ToString("F3", CultureInfo.InvariantCulture);

        private static string Describe(FillMesh mesh, int[] triangle) =>
            string.Join(", ", triangle.Select(corner => At(mesh, corner).ToString("F3", CultureInfo.InvariantCulture) + " " + MarkOf(mesh, corner)));
    }
}
