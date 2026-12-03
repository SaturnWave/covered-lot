namespace CoveredLot.Core.Drawing
{
    /// <summary>
    /// One step of an outline the design draws, in absolute coordinates of thousandths of a unit (<see cref="Milli"/>), as
    /// SVG path data reads once its relative and shorthand commands are resolved: a move, a line, a cubic or quadratic
    /// curve, an elliptical arc in SVG's endpoint form, or a close. Closed; only <see cref="PathData"/> makes commands.
    /// </summary>
    public abstract class PathCommand
    {
        private PathCommand()
        {
        }

        /// <summary>Starts a new part of the outline at the point.</summary>
        public sealed class MoveTo : PathCommand
        {
            internal MoveTo(Milli x, Milli y)
            {
                X = x;
                Y = y;
            }

            public Milli X { get; }

            public Milli Y { get; }
        }

        /// <summary>A straight line to the point.</summary>
        public sealed class LineTo : PathCommand
        {
            internal LineTo(Milli x, Milli y)
            {
                X = x;
                Y = y;
            }

            public Milli X { get; }

            public Milli Y { get; }
        }

        /// <summary>A cubic Bezier curve to the point, pulled by two control points.</summary>
        public sealed class CubicTo : PathCommand
        {
            internal CubicTo(Milli x1, Milli y1, Milli x2, Milli y2, Milli x, Milli y)
            {
                X1 = x1;
                Y1 = y1;
                X2 = x2;
                Y2 = y2;
                X = x;
                Y = y;
            }

            public Milli X1 { get; }

            public Milli Y1 { get; }

            public Milli X2 { get; }

            public Milli Y2 { get; }

            public Milli X { get; }

            public Milli Y { get; }
        }

        /// <summary>A quadratic Bezier curve to the point, pulled by one control point.</summary>
        public sealed class QuadTo : PathCommand
        {
            internal QuadTo(Milli x1, Milli y1, Milli x, Milli y)
            {
                X1 = x1;
                Y1 = y1;
                X = x;
                Y = y;
            }

            public Milli X1 { get; }

            public Milli Y1 { get; }

            public Milli X { get; }

            public Milli Y { get; }
        }

        /// <summary>
        /// An elliptical arc to the point, as SVG gives it: the ellipse's radii and the rotation of its x axis, in thousandths
        /// of a degree, and which of the four possible arcs it is.
        /// </summary>
        public sealed class ArcTo : PathCommand
        {
            internal ArcTo(Milli radiusX, Milli radiusY, Milli rotation, bool largeArc, bool sweep, Milli x, Milli y)
            {
                RadiusX = radiusX;
                RadiusY = radiusY;
                Rotation = rotation;
                LargeArc = largeArc;
                Sweep = sweep;
                X = x;
                Y = y;
            }

            public Milli RadiusX { get; }

            public Milli RadiusY { get; }

            /// <summary>The rotation of the ellipse's x axis, in thousandths of a degree.</summary>
            public Milli Rotation { get; }

            /// <summary>Whether the arc spans more than 180 degrees.</summary>
            public bool LargeArc { get; }

            /// <summary>Whether the arc turns the positive way, clockwise on a screen whose y axis points down.</summary>
            public bool Sweep { get; }

            public Milli X { get; }

            public Milli Y { get; }
        }

        /// <summary>Closes the current part of the outline back to its start.</summary>
        public sealed class Close : PathCommand
        {
            internal Close()
            {
            }
        }
    }
}
