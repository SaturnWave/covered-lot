using System;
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

        /// <summary>The straight pieces of a round join's arc.</summary>
        private const int JoinArcSteps = 6;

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

        /// <summary>Fills a closed polygon in one colour.</summary>
        public static void FillPolygon(Painter2D painter, Vector2[] points, int count, Vector2 offset, Color colour)
        {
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
        /// draws two lengths. The painter's dash pattern is not used, so that every shape dashes the same way.
        /// </summary>
        public static void StrokeDashedPolygon(Painter2D painter, Vector2[] points, int count, Vector2 offset, float dash, float gap)
        {
            float into = 0f;
            bool drawing = true;
            painter.BeginPath();
            for (int index = 0; index < count; index++)
            {
                Vector2 a = points[index] + offset;
                Vector2 b = points[(index + 1) % count] + offset;
                into = DashSegment(painter, a, b, dash, gap, into, ref drawing);
            }

            painter.Stroke();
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
