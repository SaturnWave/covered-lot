using System;
using System.Collections.Generic;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// The design's shapes as Painter2D paths (Covered Lot v2: covered-lot-game.js and covered-lot-game-v2.js): a piece's
    /// nose, the chamfered plates of the chrome, the six colour marks, circles, dashed outlines and the icons' path data.
    /// Points go into caller-owned buffers, so drawing a frame allocates nothing.
    /// </summary>
    public static class Shapes
    {
        /// <summary>The handle length that makes four cubic curves a circle.</summary>
        private const float CircleHandle = 0.5522848f;

        /// <summary>SVG's default stroke-miterlimit: a mitre at most four half-widths from its corner.</summary>
        private const float MitreLimit = 4f;

        /// <summary>The cosine of the turn past which a corner is a sharp one: 60 degrees.</summary>
        private const float SharpCorner = 0.5f;

        /// <summary>Two places of a dash nearer to each other than this are one: what rounding leaves between them is too short to have a direction.</summary>
        private const float SamePlace = 1e-3f;

        /// <summary>The straight pieces of a round join's arc.</summary>
        private const int JoinArcSteps = 6;

        /// <summary>
        /// The one mesh every polygon is filled in, as every bevel is built in one (<see cref="Bevel"/>): generateVisualContent
        /// runs on the main thread, one element at a time, and each polygon's mesh is copied out before the next is built.
        /// </summary>
        private static readonly FillMesh PolygonMesh = new();

        /// <summary>Whether the log has been told once that a polygon's mesh could not be built, so Painter2D filled it.</summary>
        private static bool _toldOfPainterFill;

        /// <summary>
        /// The six corners of a piece's top, centred on (0,0): a w x h box whose two front corners are cut by k (the
        /// prototype's nose), k held to half of the shorter side.
        /// </summary>
        public static void Nose(Vector2[] into, float w, float h, Facing facing, float k)
        {
            float a = -w / 2f;
            float b = -h / 2f;
            float c = w / 2f;
            float d = h / 2f;
            k = Mathf.Max(0f, Mathf.Min(k, Mathf.Min(w / 2f, h / 2f)));
            switch (facing)
            {
                case Facing.North:
                    Set(into, new Vector2(a + k, b), new Vector2(c - k, b), new Vector2(c, b + k), new Vector2(c, d), new Vector2(a, d), new Vector2(a, b + k));
                    break;
                case Facing.South:
                    Set(into, new Vector2(a, b), new Vector2(c, b), new Vector2(c, d - k), new Vector2(c - k, d), new Vector2(a + k, d), new Vector2(a, d - k));
                    break;
                case Facing.East:
                    Set(into, new Vector2(a, b), new Vector2(c - k, b), new Vector2(c, b + k), new Vector2(c, d - k), new Vector2(c - k, d), new Vector2(a, d));
                    break;
                case Facing.West:
                    Set(into, new Vector2(a + k, b), new Vector2(c, b), new Vector2(c, d), new Vector2(a + k, d), new Vector2(a, d - k), new Vector2(a, b + k));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(facing), "A piece has no nose for this facing.");
            }
        }

        /// <summary>The eight corners of a rectangle whose corners are cut by c, as the design's clip-path octagons.</summary>
        public static void Octagon(Vector2[] into, float x, float y, float w, float h, float c)
        {
            c = Mathf.Max(0f, Mathf.Min(c, Mathf.Min(w / 2f, h / 2f)));
            into[0] = new Vector2(x + c, y);
            into[1] = new Vector2(x + w - c, y);
            into[2] = new Vector2(x + w, y + c);
            into[3] = new Vector2(x + w, y + h - c);
            into[4] = new Vector2(x + w - c, y + h);
            into[5] = new Vector2(x + c, y + h);
            into[6] = new Vector2(x, y + h - c);
            into[7] = new Vector2(x, y + c);
        }

        /// <summary>Adds a closed polygon of the first count points, moved by the offset, to the painter's path.</summary>
        public static void Polygon(Painter2D painter, Vector2[] points, int count, Vector2 offset)
        {
            painter.MoveTo(points[0] + offset);
            for (int index = 1; index < count; index++)
            {
                painter.LineTo(points[index] + offset);
            }

            painter.ClosePath();
        }

        /// <summary>
        /// Fills a closed polygon of the first count points, moved by the offset, in one colour, its edges smoothed as
        /// Painter2D smooths a fill and no pixel inside it left out (<see cref="FillMesh"/>, Q178). A polygon whose mesh
        /// cannot be built (one that crosses itself, or one whose mesh would need more vertices than Unity allocates for one)
        /// is filled with the context's painter, as every polygon was before.
        /// </summary>
        public static void FillPolygon(MeshGenerationContext context, Vector2[] points, int count, Vector2 offset, Color colour)
        {
            if (PolygonMesh.Build(points, count, offset, colour))
            {
                Meshes.Draw(context, PolygonMesh.Vertices, PolygonMesh.Indices);
                return;
            }

            if (!_toldOfPainterFill)
            {
                _toldOfPainterFill = true;
                Debug.LogWarning("Shapes.FillPolygon: a polygon's mesh could not be built, so Painter2D fills it, and may leave pixels out (Q178).");
            }

            Painter2D painter = context.painter2D;
            painter.fillColor = colour;
            painter.BeginPath();
            Polygon(painter, points, count, offset);
            painter.Fill();
        }

        /// <summary>Fills a rectangle in one colour.</summary>
        public static void FillRect(Painter2D painter, float x, float y, float w, float h, Color colour)
        {
            painter.fillColor = colour;
            painter.BeginPath();
            painter.MoveTo(new Vector2(x, y));
            painter.LineTo(new Vector2(x + w, y));
            painter.LineTo(new Vector2(x + w, y + h));
            painter.LineTo(new Vector2(x, y + h));
            painter.ClosePath();
            painter.Fill();
        }

        /// <summary>
        /// Strokes a closed polygon as SVG strokes it, as one filled ring: the outline moved out by half the width and in by
        /// half the width, each side joined as the stroke's joins (a mitre, or an arc for round joins) at every corner that
        /// turns away from it and cut where a corner turns toward it, filled by the even-odd rule. Every pixel of the stroke
        /// is covered once, so a translucent stroke shows no brighter spots where Unity's stroke lays its joins over its
        /// segments (a star's points). A mitre longer than SVG's limit of four half-widths is cut as a bevel. The polygon's
        /// turns must leave the inner side clear of itself, as a star's do under its strokes.
        /// </summary>
        public static void FillStroke(Painter2D painter, Vector2[] points, int count, float width, LineJoin join, Color colour)
        {
            if (count < 3 || width <= 0f)
            {
                return;
            }

            float area = 0f;
            for (int index = 0; index < count; index++)
            {
                Vector2 a = points[index];
                Vector2 b = points[(index + 1) % count];
                area += (a.x * b.y) - (b.x * a.y);
            }

            float clockwise = area >= 0f ? 1f : -1f;
            painter.fillColor = colour;
            painter.BeginPath();
            StrokeSide(painter, points, count, width / 2f, clockwise, join);
            StrokeSide(painter, points, count, -width / 2f, clockwise, join);
            painter.Fill(FillRule.OddEven);
        }

        /// <summary>
        /// One side of a stroke: the outline moved out (a positive distance) or in (a negative one), joined at each corner
        /// whose turn takes it away from that side (outside at a convex corner, inside at a concave one), and cut where the
        /// two moved edges meet at the others. The polygon turns clockwise on the screen when clockwise is 1.
        /// </summary>
        private static void StrokeSide(Painter2D painter, Vector2[] points, int count, float distance, float clockwise, LineJoin join)
        {
            float half = Mathf.Abs(distance);
            float side = Mathf.Sign(distance) * clockwise;
            bool first = true;
            for (int index = 0; index < count; index++)
            {
                Vector2 here = points[index];
                Vector2 into = (here - points[(index + count - 1) % count]).normalized;
                Vector2 onward = (points[(index + 1) % count] - here).normalized;
                var a = new Vector2(into.y * side, -into.x * side);
                var b = new Vector2(onward.y * side, -onward.x * side);
                bool convex = (((into.x * onward.y) - (into.y * onward.x)) * clockwise) > 0f;
                bool joined = convex == (distance > 0f);
                Vector2 mitre = here + ((a + b) * (half / Mathf.Max(0.0001f, 1f + Vector2.Dot(a, b))));
                if (!joined || (join == LineJoin.Miter && Vector2.Distance(mitre, here) <= MitreLimit * half))
                {
                    StrokeTo(painter, ref first, mitre);
                }
                else if (join == LineJoin.Round)
                {
                    float from = Mathf.Atan2(a.y, a.x);
                    float span = Mathf.DeltaAngle(from * Mathf.Rad2Deg, Mathf.Atan2(b.y, b.x) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    for (int step = 0; step <= JoinArcSteps; step++)
                    {
                        float angle = from + (span * step / JoinArcSteps);
                        StrokeTo(painter, ref first, here + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * half));
                    }
                }
                else
                {
                    StrokeTo(painter, ref first, here + (a * half));
                    StrokeTo(painter, ref first, here + (b * half));
                }
            }

            painter.ClosePath();
        }

        private static void StrokeTo(Painter2D painter, ref bool first, Vector2 point)
        {
            if (first)
            {
                painter.MoveTo(point);
                first = false;
            }
            else
            {
                painter.LineTo(point);
            }
        }

        /// <summary>Strokes a rectangle's outline.</summary>
        public static void StrokeRect(Painter2D painter, float x, float y, float w, float h, Color colour, float width)
        {
            painter.strokeColor = colour;
            painter.lineWidth = width;
            painter.lineJoin = LineJoin.Miter;
            painter.BeginPath();
            painter.MoveTo(new Vector2(x, y));
            painter.LineTo(new Vector2(x + w, y));
            painter.LineTo(new Vector2(x + w, y + h));
            painter.LineTo(new Vector2(x, y + h));
            painter.ClosePath();
            painter.Stroke();
        }

        /// <summary>Adds a circle of four cubic curves to the painter's path.</summary>
        public static void Circle(Painter2D painter, Vector2 centre, float radius)
        {
            float h = radius * CircleHandle;
            painter.MoveTo(centre + new Vector2(radius, 0f));
            painter.BezierCurveTo(centre + new Vector2(radius, h), centre + new Vector2(h, radius), centre + new Vector2(0f, radius));
            painter.BezierCurveTo(centre + new Vector2(-h, radius), centre + new Vector2(-radius, h), centre + new Vector2(-radius, 0f));
            painter.BezierCurveTo(centre + new Vector2(-radius, -h), centre + new Vector2(-h, -radius), centre + new Vector2(0f, -radius));
            painter.BezierCurveTo(centre + new Vector2(h, -radius), centre + new Vector2(radius, -h), centre + new Vector2(radius, 0f));
            painter.ClosePath();
        }

        /// <summary>Fills a circle in one colour.</summary>
        public static void FillCircle(Painter2D painter, Vector2 centre, float radius, Color colour)
        {
            painter.fillColor = colour;
            painter.BeginPath();
            Circle(painter, centre, radius);
            painter.Fill();
        }

        /// <summary>Fills circles as large as each other in one colour, all in one path; of no centres it draws nothing.</summary>
        public static void FillCircles(Painter2D painter, IReadOnlyList<Vector2> centres, float radius, Color colour)
        {
            if (centres.Count == 0)
            {
                return;
            }

            painter.fillColor = colour;
            painter.BeginPath();
            foreach (Vector2 centre in centres)
            {
                Circle(painter, centre, radius);
            }

            painter.Fill();
        }

        /// <summary>
        /// Fills a colour's mark at a size u around the centre (the prototype's markPath): red a disc, blue a bar, yellow a
        /// ring, green a diamond, pink a square, orange a plus.
        /// </summary>
        public static void FillMark(Painter2D painter, MarkShape shape, float u, Vector2 centre, Color colour)
        {
            painter.fillColor = colour;
            painter.BeginPath();
            AddMark(painter, shape, u, centre);
            painter.Fill(FillRule.OddEven);
        }

        /// <summary>Strokes a colour's mark's outline, as the prototype's marks drawn in a colour with an ink stroke.</summary>
        public static void StrokeMark(Painter2D painter, MarkShape shape, float u, Vector2 centre, Color colour, float width)
        {
            painter.strokeColor = colour;
            painter.lineWidth = width;
            painter.lineJoin = LineJoin.Miter;
            painter.BeginPath();
            AddMark(painter, shape, u, centre);
            painter.Stroke();
        }

        /// <summary>Adds a colour's mark to the painter's path.</summary>
        public static void AddMark(Painter2D painter, MarkShape shape, float u, Vector2 centre)
        {
            switch (shape)
            {
                case MarkShape.Disc:
                    Circle(painter, centre, u * 0.92f);
                    break;
                case MarkShape.Ring:
                    Circle(painter, centre, u * 0.98f);
                    Circle(painter, centre, u * 0.5f);
                    break;
                case MarkShape.Bar:
                    AddRect(painter, centre, u * 1.15f, u * 0.36f);
                    break;
                case MarkShape.Diamond:
                    float d = u * 1.12f;
                    painter.MoveTo(centre + new Vector2(0f, -d));
                    painter.LineTo(centre + new Vector2(d, 0f));
                    painter.LineTo(centre + new Vector2(0f, d));
                    painter.LineTo(centre + new Vector2(-d, 0f));
                    painter.ClosePath();
                    break;
                case MarkShape.Square:
                    AddRect(painter, centre, u * 0.8f, u * 0.8f);
                    break;
                case MarkShape.Plus:
                    float l = u * 1.1f;
                    float t = u * 0.33f;
                    painter.MoveTo(centre + new Vector2(-t, -l));
                    painter.LineTo(centre + new Vector2(t, -l));
                    painter.LineTo(centre + new Vector2(t, -t));
                    painter.LineTo(centre + new Vector2(l, -t));
                    painter.LineTo(centre + new Vector2(l, t));
                    painter.LineTo(centre + new Vector2(t, t));
                    painter.LineTo(centre + new Vector2(t, l));
                    painter.LineTo(centre + new Vector2(-t, l));
                    painter.LineTo(centre + new Vector2(-t, t));
                    painter.LineTo(centre + new Vector2(-l, t));
                    painter.LineTo(centre + new Vector2(-l, -t));
                    painter.LineTo(centre + new Vector2(-t, -t));
                    painter.ClosePath();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(shape), "There is no outline for this mark.");
            }
        }

        /// <summary>
        /// The contours of path data as polygons, scaled and moved as <see cref="AddPath"/> draws them: lines as they are,
        /// quadratic and cubic curves cut into chords that stay within the tolerance of the curve (Wang's bound on the
        /// second differences), and a contour that ends where it began without that point again, so that no edge has no
        /// length. Filled as polygons, a letter's outline keeps its curves exactly, where the painter's own curves are cut
        /// coarser, and its edges are smoothed all round. Arcs are not flattened here: no outline drawn this way has one.
        /// </summary>
        public static List<Vector2[]> Contours(ReadOnlyArray<PathCommand> path, Vector2 origin, float scale, float tolerance)
        {
            var contours = new List<Vector2[]>();
            var points = new List<Vector2>();
            Vector2 current = origin;
            foreach (PathCommand command in path)
            {
                switch (command)
                {
                    case PathCommand.MoveTo move:
                        EndContour(points, contours);
                        current = Point(move.X, move.Y, origin, scale);
                        points.Add(current);
                        break;
                    case PathCommand.LineTo line:
                        current = Point(line.X, line.Y, origin, scale);
                        points.Add(current);
                        break;
                    case PathCommand.QuadTo quad:
                    {
                        Vector2 control = Point(quad.X1, quad.Y1, origin, scale);
                        Vector2 end = Point(quad.X, quad.Y, origin, scale);
                        int chords = Chords((current - (2f * control) + end).magnitude * (2f / 8f), tolerance);
                        for (int chord = 1; chord <= chords; chord++)
                        {
                            float t = (float)chord / chords;
                            float u = 1f - t;
                            points.Add((u * u * current) + (2f * u * t * control) + (t * t * end));
                        }

                        current = end;
                        break;
                    }

                    case PathCommand.CubicTo cubic:
                    {
                        Vector2 first = Point(cubic.X1, cubic.Y1, origin, scale);
                        Vector2 second = Point(cubic.X2, cubic.Y2, origin, scale);
                        Vector2 end = Point(cubic.X, cubic.Y, origin, scale);
                        float bend = Mathf.Max((current - (2f * first) + second).magnitude, (first - (2f * second) + end).magnitude);
                        int chords = Chords(bend * (6f / 8f), tolerance);
                        for (int chord = 1; chord <= chords; chord++)
                        {
                            float t = (float)chord / chords;
                            float u = 1f - t;
                            points.Add((u * u * u * current) + (3f * u * u * t * first) + (3f * u * t * t * second) + (t * t * t * end));
                        }

                        current = end;
                        break;
                    }

                    case PathCommand.Close:
                        EndContour(points, contours);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(path), "Only lines and curves are cut into a contour: this path has another command.");
                }
            }

            EndContour(points, contours);
            return contours;
        }

        /// <summary>
        /// Adds path data made of lines to the painter's path, scaled and moved as <see cref="AddPath"/> adds it, with each
        /// open subpath's two ends moved out along its first and last lines by the given length: a flush-ended stroke of
        /// it then covers what SVG's square caps cover. A closed subpath has no ends; a path with any other command throws.
        /// </summary>
        public static void AddLinesWithSquareEnds(Painter2D painter, ReadOnlyArray<PathCommand> path, Vector2 origin, float scale, float extension)
        {
            foreach ((Vector2[] points, bool closed) in RunsWithSquareEnds(path, origin, scale, extension))
            {
                painter.MoveTo(points[0]);
                for (int index = 1; index < points.Length; index++)
                {
                    painter.LineTo(points[index]);
                }

                if (closed)
                {
                    painter.ClosePath();
                }
            }
        }

        /// <summary>
        /// The subpaths <see cref="AddLinesWithSquareEnds"/> adds, each with whether it is closed: the path's points scaled
        /// and moved, each open subpath's two ends moved out along its first and last lines by the extension.
        /// </summary>
        internal static List<(Vector2[] Points, bool Closed)> RunsWithSquareEnds(ReadOnlyArray<PathCommand> path, Vector2 origin, float scale, float extension)
        {
            var runs = new List<(Vector2[] Points, bool Closed)>();
            var points = new List<Vector2>();
            foreach (PathCommand command in path)
            {
                switch (command)
                {
                    case PathCommand.MoveTo move:
                        EndRun(points, runs, extension, closed: false);
                        points.Add(Point(move.X, move.Y, origin, scale));
                        break;
                    case PathCommand.LineTo line:
                        points.Add(Point(line.X, line.Y, origin, scale));
                        break;
                    case PathCommand.Close:
                        EndRun(points, runs, extension, closed: true);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(path), "Only lines are drawn with square ends: this path has another command.");
                }
            }

            EndRun(points, runs, extension, closed: false);
            return runs;
        }

        /// <summary>Ends one subpath of lines: kept, its ends moved out by the extension unless it is closed, when it has a line; the list is emptied.</summary>
        private static void EndRun(List<Vector2> points, List<(Vector2[] Points, bool Closed)> runs, float extension, bool closed)
        {
            if (points.Count > 1)
            {
                int last = points.Count - 1;
                if (!closed)
                {
                    points[0] += (points[0] - points[1]).normalized * extension;
                    points[last] += (points[last] - points[last - 1]).normalized * extension;
                }

                runs.Add((points.ToArray(), closed));
            }

            points.Clear();
        }

        /// <summary>
        /// The polygon clipped to a convex one (Sutherland and Hodgman): the parts of the polygon that lie inside it, as one
        /// polygon, the convex one's edges cutting it straight. The convex polygon's corners may run either way round.
        /// </summary>
        public static Vector2[] ClipToConvex(Vector2[] polygon, Vector2[] convex, int convexCount)
        {
            float turn = Mathf.Sign(SignedArea(convex, convexCount));
            var kept = new List<Vector2>(polygon);
            for (int edge = 0; edge < convexCount && kept.Count > 0; edge++)
            {
                Vector2 a = convex[edge];
                Vector2 b = convex[(edge + 1) % convexCount];
                var input = kept;
                kept = new List<Vector2>(input.Count + 4);
                for (int index = 0; index < input.Count; index++)
                {
                    Vector2 here = input[index];
                    Vector2 next = input[(index + 1) % input.Count];
                    float sideHere = turn * Cross(b - a, here - a);
                    float sideNext = turn * Cross(b - a, next - a);
                    if (sideHere >= 0f)
                    {
                        kept.Add(here);
                    }

                    if ((sideHere >= 0f) != (sideNext >= 0f))
                    {
                        kept.Add(here + ((next - here) * (sideHere / (sideHere - sideNext))));
                    }
                }
            }

            return kept.ToArray();
        }

        /// <summary>The polygon's signed area: positive when its corners run clockwise on the screen, whose y grows down.</summary>
        public static float SignedArea(Vector2[] points, int count)
        {
            float twice = 0f;
            for (int index = 0; index < count; index++)
            {
                twice += Cross(points[index], points[(index + 1) % count]);
            }

            return twice / 2f;
        }

        /// <summary>
        /// Adds path data to the painter's path, scaled and moved: each point p is drawn at origin + p x scale. Arcs become
        /// cubic curves of at most a quarter turn each, from SVG's endpoint form; an arc with no length is left out. Only
        /// circular arcs are drawn, as every icon's are: an arc whose two radii differ, or that is turned, throws, as any
        /// command the painter cannot draw does.
        /// </summary>
        public static void AddPath(Painter2D painter, ReadOnlyArray<PathCommand> path, Vector2 origin, float scale)
        {
            Vector2 current = origin;
            Vector2 start = origin;
            foreach (PathCommand command in path)
            {
                switch (command)
                {
                    case PathCommand.MoveTo move:
                        current = Point(move.X, move.Y, origin, scale);
                        start = current;
                        painter.MoveTo(current);
                        break;
                    case PathCommand.LineTo line:
                        current = Point(line.X, line.Y, origin, scale);
                        painter.LineTo(current);
                        break;
                    case PathCommand.CubicTo cubic:
                        current = Point(cubic.X, cubic.Y, origin, scale);
                        painter.BezierCurveTo(Point(cubic.X1, cubic.Y1, origin, scale), Point(cubic.X2, cubic.Y2, origin, scale), current);
                        break;
                    case PathCommand.QuadTo quad:
                        current = Point(quad.X, quad.Y, origin, scale);
                        painter.QuadraticCurveTo(Point(quad.X1, quad.Y1, origin, scale), current);
                        break;
                    case PathCommand.ArcTo arc:
                        if (arc.RadiusX.Thousandths != arc.RadiusY.Thousandths || arc.Rotation.Thousandths != 0)
                        {
                            throw new ArgumentOutOfRangeException(nameof(path), "The painter draws circular arcs only: this arc's two radii differ, or it is turned.");
                        }

                        Vector2 end = Point(arc.X, arc.Y, origin, scale);
                        AddArc(painter, current, end, Units(arc.RadiusX) * scale, arc.LargeArc, arc.Sweep);
                        current = end;
                        break;
                    case PathCommand.Close:
                        painter.ClosePath();
                        current = start;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(path), "The painter has no stroke for this kind of path command.");
                }
            }
        }

        /// <summary>
        /// Strokes the dashes of a closed polygon: dash, then gap, from its first corner round, as SVG's stroke-dasharray
        /// draws two lengths. The painter's dash pattern is not used, so that every shape dashes the same way. Each side's
        /// part of a dash is its own stroke, cut square at the corner (<see cref="DashedSides"/> gives them).
        /// </summary>
        public static void StrokeDashedPolygon(Painter2D painter, Vector2[] points, int count, Vector2 offset, float dash, float gap) =>
            StrokeRuns(painter, DashedSides(points, count, offset, dash, gap));

        /// <summary>
        /// Strokes the dashes of a run of lines from its first point to its last, dash, then gap, as
        /// <see cref="StrokeDashedPolygon"/> does those of a closed one.
        /// </summary>
        public static void StrokeDashedRun(Painter2D painter, Vector2[] points, int count, float dash, float gap) =>
            StrokeRuns(painter, Dashes(points, count, count - 1, Vector2.zero, dash, gap));

        private static void StrokeRuns(Painter2D painter, List<Vector2[]> runs)
        {
            painter.BeginPath();
            foreach (Vector2[] run in runs)
            {
                for (int index = 1; index < run.Length; index++)
                {
                    painter.MoveTo(run[index - 1]);
                    painter.LineTo(run[index]);
                }
            }

            painter.Stroke();
        }

        /// <summary>
        /// The dashes of a closed polygon, dash then gap from its first corner round, each as the points it runs through: a
        /// dash that reaches a corner turns it, so it holds the corner's point too.
        /// </summary>
        public static List<Vector2[]> DashedSides(Vector2[] points, int count, Vector2 offset, float dash, float gap) =>
            Dashes(points, count, count, offset, dash, gap);

        /// <summary>The dashes along this many sides from the first point on: all of a closed polygon's, or all but the one that would close it.</summary>
        private static List<Vector2[]> Dashes(Vector2[] points, int count, int sides, Vector2 offset, float dash, float gap)
        {
            var dashes = new List<Vector2[]>();
            var run = new List<Vector2>();
            float into = 0f;
            bool drawing = true;
            for (int side = 0; side < sides; side++)
            {
                Vector2 a = points[side] + offset;
                Vector2 b = points[(side + 1) % count] + offset;
                float length = Vector2.Distance(a, b);
                if (length <= 0f)
                {
                    continue;
                }

                Vector2 along = (b - a) / length;
                float at = 0f;
                while (at < length)
                {
                    float upTo = Mathf.Min(length, at + ((drawing ? dash : gap) - into));
                    if (drawing)
                    {
                        AddApart(run, a + (along * at));
                        AddApart(run, a + (along * upTo));
                    }

                    into += upTo - at;
                    at = upTo;
                    if (into >= (drawing ? dash : gap) - 0.0001f)
                    {
                        if (drawing && run.Count > 1)
                        {
                            dashes.Add(run.ToArray());
                        }

                        run.Clear();
                        into = 0f;
                        drawing = !drawing;
                    }
                }
            }

            if (drawing && run.Count > 1)
            {
                dashes.Add(run.ToArray());
            }

            return dashes;
        }

        /// <summary>Adds a place to a dash, unless it is the one the dash has come to.</summary>
        private static void AddApart(List<Vector2> run, Vector2 place)
        {
            if (run.Count == 0 || Vector2.Distance(run[run.Count - 1], place) > SamePlace)
            {
                run.Add(place);
            }
        }

        /// <summary>
        /// Adds to the painter's path the dashes of a closed polygon's outline this wide, as SVG strokes a dashed polygon
        /// (<see cref="DashedOutlines"/>), each dash its own outline, all wound the same way, so that one fill of the path
        /// (NonZero) covers what dashes overlap once: a translucent outline, or two outlines that meet, show no brighter
        /// spots. The caller fills the path.
        /// </summary>
        public static void AddDashedOutline(Painter2D painter, Vector2[] points, int count, Vector2 offset, float width, float dash, float gap)
        {
            foreach (Vector2[] outline in DashedOutlines(points, count, offset, width, dash, gap))
            {
                Polygon(painter, outline, outline.Length, Vector2.zero);
            }
        }

        /// <summary>
        /// The dashes of a closed polygon's outline this wide, as SVG strokes a dashed polygon: dash, then gap, from its first
        /// corner round, a dash turning a corner as one stroke with a mitred corner, and the last dash running on into the
        /// first where the outline closes in a dash; each dash's outline is wound clockwise on the screen.
        /// </summary>
        internal static List<Vector2[]> DashedOutlines(Vector2[] points, int count, Vector2 offset, float width, float dash, float gap)
        {
            List<Vector2[]> dashes = DashedSides(points, count, offset, dash, gap);
            if (dashes.Count > 1)
            {
                Vector2[] last = dashes[dashes.Count - 1];
                Vector2[] first = dashes[0];
                if (Vector2.Distance(last[last.Length - 1], first[0]) < 2f * SamePlace)
                {
                    var joined = new Vector2[last.Length + first.Length - 1];
                    Array.Copy(last, joined, last.Length);
                    Array.Copy(first, 1, joined, last.Length, first.Length - 1);
                    dashes[0] = joined;
                    dashes.RemoveAt(dashes.Count - 1);
                }
            }

            float half = width / 2f;
            var outlines = new List<Vector2[]>(dashes.Count);
            foreach (Vector2[] run in dashes)
            {
                Vector2[] outline = StrokeOutline(ClearOfSharpCorners(run, half), half);
                if (SignedArea(outline, outline.Length) < 0f)
                {
                    Array.Reverse(outline);
                }

                outlines.Add(outline);
            }

            return outlines;
        }

        /// <summary>
        /// An open polyline without the places nearer to one of its sharp corners than a line of this half-width reaches into the
        /// corner: beside them the line's inner side would lie past the corner's mitre, and run back over itself. Its ends stay.
        /// </summary>
        private static Vector2[] ClearOfSharpCorners(Vector2[] run, float half)
        {
            var corners = new List<(Vector2 Place, float Reach)>();
            for (int index = 1; index < run.Length - 1; index++)
            {
                float cosine = Vector2.Dot(Normal(run[index - 1], run[index]), Normal(run[index], run[index + 1]));
                if (cosine < SharpCorner)
                {
                    corners.Add((run[index], half * Mathf.Sqrt((1f - cosine) / (1f + cosine))));
                }
            }

            if (corners.Count == 0)
            {
                return run;
            }

            var clear = new List<Vector2>(run.Length);
            for (int index = 0; index < run.Length; index++)
            {
                bool isAnEnd = index == 0 || index == run.Length - 1;
                if (isAnEnd || corners.TrueForAll(corner => run[index] == corner.Place || Vector2.Distance(run[index], corner.Place) > corner.Reach))
                {
                    clear.Add(run[index]);
                }
            }

            return clear.ToArray();
        }

        /// <summary>The outline of an open polyline stroked this half-width: its ends cut square across it, its corners mitred.</summary>
        internal static Vector2[] StrokeOutline(Vector2[] run, float half)
        {
            int last = run.Length - 1;
            var outline = new Vector2[run.Length * 2];
            for (int index = 0; index <= last; index++)
            {
                Vector2 before = Normal(run[Math.Max(0, index - 1)], run[Math.Max(1, index)]);
                Vector2 after = Normal(run[Math.Min(last - 1, index)], run[Math.Min(last, index + 1)]);
                Vector2 mitre = index == 0 ? before : index == last ? after : Mitre(before, after);
                outline[index] = run[index] + (mitre * half);
                outline[outline.Length - 1 - index] = run[index] - (mitre * half);
            }

            return outline;
        }

        /// <summary>The unit normal of the line from a to b, to its left on the screen.</summary>
        private static Vector2 Normal(Vector2 a, Vector2 b)
        {
            Vector2 along = (b - a).normalized;
            return new Vector2(-along.y, along.x);
        }

        /// <summary>The offset of a mitred corner between two lines' unit normals, as a multiple of the half-width.</summary>
        private static Vector2 Mitre(Vector2 before, Vector2 after)
        {
            Vector2 between = (before + after).normalized;
            float cosine = Vector2.Dot(between, before);
            return cosine > 0.25f ? between / cosine : before;
        }

        /// <summary>
        /// Strokes a straight line dashed as the browser dashes a border this thick (Chromium's StrokeData): under 3 units
        /// thick, dashes three times the thickness long and gaps first twice it (both the thickness from 3 units on); the
        /// gaps are then evened so that a whole number of dashes fills the line, with a dash at each end, taking the count of
        /// dashes whose gap comes nearer the first one. A line no longer than two dashes is drawn whole. The painter's width
        /// and colour are the caller's; the ends are cut square, as a border's dashes are.
        /// </summary>
        public static void StrokeBorderDashes(Painter2D painter, Vector2 a, Vector2 b, float thickness)
        {
            float length = Vector2.Distance(a, b);
            float dash = thickness * (thickness >= 3f ? 1f : 3f);
            float gap = thickness * (thickness >= 3f ? 1f : 2f);
            painter.lineCap = LineCap.Butt;
            if (length <= dash * 2f)
            {
                painter.BeginPath();
                painter.MoveTo(a);
                painter.LineTo(b);
                painter.Stroke();
                return;
            }

            float fewer = Mathf.Floor((length + gap) / (dash + gap));
            float fewerGap = (length - (fewer * dash)) / (fewer - 1f);
            float moreGap = (length - ((fewer + 1f) * dash)) / fewer;
            float evened = moreGap <= 0f || Mathf.Abs(fewerGap - gap) < Mathf.Abs(moreGap - gap) ? fewerGap : moreGap;
            StrokeDashedLine(painter, a, b, dash, evened);
        }

        /// <summary>Strokes the dashes of one straight line, dash then gap from its start.</summary>
        public static void StrokeDashedLine(Painter2D painter, Vector2 a, Vector2 b, float dash, float gap)
        {
            bool drawing = true;
            painter.BeginPath();
            DashSegment(painter, a, b, dash, gap, 0f, ref drawing);
            painter.Stroke();
        }

        private static float DashSegment(Painter2D painter, Vector2 a, Vector2 b, float dash, float gap, float into, ref bool drawing)
        {
            float length = Vector2.Distance(a, b);
            if (length <= 0f)
            {
                return into;
            }

            Vector2 along = (b - a) / length;
            float at = 0f;
            while (at < length)
            {
                float run = (drawing ? dash : gap) - into;
                float upTo = Mathf.Min(length, at + run);
                if (drawing)
                {
                    painter.MoveTo(a + (along * at));
                    painter.LineTo(a + (along * upTo));
                }

                into += upTo - at;
                at = upTo;
                if (into >= (drawing ? dash : gap) - 0.0001f)
                {
                    into = 0f;
                    drawing = !drawing;
                }
            }

            return into;
        }

        private static void AddRect(Painter2D painter, Vector2 centre, float halfWidth, float halfHeight)
        {
            painter.MoveTo(centre + new Vector2(-halfWidth, -halfHeight));
            painter.LineTo(centre + new Vector2(halfWidth, -halfHeight));
            painter.LineTo(centre + new Vector2(halfWidth, halfHeight));
            painter.LineTo(centre + new Vector2(-halfWidth, halfHeight));
            painter.ClosePath();
        }

        /// <summary>A circular arc in SVG's endpoint form as cubic curves, the radius grown to reach when it is too short.</summary>
        private static void AddArc(Painter2D painter, Vector2 from, Vector2 to, float radius, bool largeArc, bool sweep)
        {
            Vector2 half = (from - to) / 2f;
            float halfSquared = half.sqrMagnitude;
            if (halfSquared <= 0f || radius <= 0f)
            {
                return;
            }

            radius = Mathf.Max(radius, Mathf.Sqrt(halfSquared));
            float root = Mathf.Sqrt(Mathf.Max(0f, ((radius * radius) - halfSquared) / halfSquared)) * (largeArc == sweep ? -1f : 1f);
            Vector2 centre = new Vector2(root * half.y, -root * half.x) + ((from + to) / 2f);
            float startAngle = Mathf.Atan2(from.y - centre.y, from.x - centre.x);
            float endAngle = Mathf.Atan2(to.y - centre.y, to.x - centre.x);
            float span = endAngle - startAngle;
            if (sweep && span < 0f)
            {
                span += 2f * Mathf.PI;
            }
            else if (!sweep && span > 0f)
            {
                span -= 2f * Mathf.PI;
            }

            int pieces = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(span) / (Mathf.PI / 2f) - 0.0001f));
            float step = span / pieces;
            float handle = 4f / 3f * Mathf.Tan(step / 4f) * radius;
            float angle = startAngle;
            for (int piece = 0; piece < pieces; piece++)
            {
                float next = angle + step;
                var p0 = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var p3 = new Vector2(Mathf.Cos(next), Mathf.Sin(next));
                Vector2 c1 = centre + (p0 * radius) + (new Vector2(-p0.y, p0.x) * handle);
                Vector2 c2 = centre + (p3 * radius) - (new Vector2(-p3.y, p3.x) * handle);
                painter.BezierCurveTo(c1, c2, centre + (p3 * radius));
                angle = next;
            }
        }

        private static Vector2 Point(Milli x, Milli y, Vector2 origin, float scale) => origin + (new Vector2(Units(x), Units(y)) * scale);

        private static float Cross(Vector2 a, Vector2 b) => (a.x * b.y) - (a.y * b.x);

        /// <summary>How many chords keep a curve within the tolerance, from its bound on how far a chord strays (Wang's formula).</summary>
        private static int Chords(float stray, float tolerance) => Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(stray / tolerance)));

        /// <summary>Ends a contour: a polygon of three corners or more is kept, without a last corner that repeats its first.</summary>
        private static void EndContour(List<Vector2> points, List<Vector2[]> contours)
        {
            if (points.Count > 1 && (points[points.Count - 1] - points[0]).sqrMagnitude < 1e-8f)
            {
                points.RemoveAt(points.Count - 1);
            }

            if (points.Count >= 3)
            {
                contours.Add(points.ToArray());
            }

            points.Clear();
        }

        private static float Units(Milli value) => value.Thousandths / 1000f;

        private static void Set(Vector2[] into, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, Vector2 p5)
        {
            into[0] = p0;
            into[1] = p1;
            into[2] = p2;
            into[3] = p3;
            into[4] = p4;
            into[5] = p5;
        }
    }
}
