using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Drawing;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The path data reader the design's icons are drawn from: it reads SVG's commands into absolute ones in thousandths of
    /// a unit, without floating point and without the device culture. The cases are Lucide's own forms: numbers run
    /// together ("-3.986-3.987", ".5.83"), relative commands, H and V, repeated parameters, arcs, quadratic curves and
    /// closes; every icon of the design reads, and each starts with an absolute move. The tests run under tr-TR and sv-SE,
    /// whose decimal comma never reaches the reader.
    /// </summary>
    public sealed class PathDataTests
    {
        [Fact]
        public void Numbers_run_together_read_as_Lucide_writes_them_with_three_decimals_rounded_half_up()
        {
            Assert.Equal(
                "M 21174 6812; A 2000 2000 0 0 0 20674 7642; L 23000 3000; A 500 500 0 0 1 22500 3500; L 22501 3501",
                Describe(PathData.Parse("M21.174 6.812a2 2 0 0 0-.5.83L23,3a.5.5 0 01-.5.5l.0014.0005")));
        }

        [Fact]
        public void Relative_commands_add_the_current_point_and_h_v_and_z_resolve_to_absolute_lines_and_closes()
        {
            Assert.Equal(
                "M 3000 3000; L 3000 8000; L 8000 8000; Z; M 12000 19000; L 5000 12000; L 12000 5000",
                Describe(PathData.Parse("M3 3v5h5z m9 16-7-7 7-7")));
        }

        [Fact]
        public void Cubic_and_quadratic_curves_and_their_relative_forms_read_their_control_points()
        {
            Assert.Equal(
                "M 14920 10000; C 14920 12000 11920 13000 11920 13000; M 124000 38000; Q 136000 32000 148000 42000; Q 150000 40000 152000 44000",
                Describe(PathData.Parse("M14.92 10c0 2-3 3-3 3M124 38Q136 32 148 42q2 -2 4 2")));
        }

        [Fact]
        public void Every_icon_of_the_design_reads_and_starts_with_an_absolute_move()
        {
            var broken = new List<string>();
            foreach (Icon icon in Enum.GetValues<Icon>())
            {
                ReadOnlyArray<PathCommand> path = Icons.PathOf(icon);
                if (path.IsEmpty || path[0] is not PathCommand.MoveTo)
                {
                    broken.Add(icon.ToString());
                }
            }

            Assert.Empty(broken);
            Assert.Equal(10, Enum.GetValues<Icon>().Length);
        }

        [Fact]
        public void Text_that_is_not_path_data_is_refused()
        {
            Assert.Throws<FormatException>(() => PathData.Parse("12 3"));
            Assert.Throws<FormatException>(() => PathData.Parse("M1 2 L"));
            Assert.Throws<FormatException>(() => PathData.Parse("M1 2 A1 1 0 2 0 3 4"));
            Assert.Throws<FormatException>(() => PathData.Parse("M1 2 T3 4"));
        }

        private static string Describe(ReadOnlyArray<PathCommand> path) => string.Join("; ", path.Select(Describe));

        private static string Describe(PathCommand command) => command switch
        {
            PathCommand.MoveTo move => "M " + N(move.X) + " " + N(move.Y),
            PathCommand.LineTo line => "L " + N(line.X) + " " + N(line.Y),
            PathCommand.CubicTo cubic => "C " + N(cubic.X1) + " " + N(cubic.Y1) + " " + N(cubic.X2) + " " + N(cubic.Y2) + " " + N(cubic.X) + " " + N(cubic.Y),
            PathCommand.QuadTo quad => "Q " + N(quad.X1) + " " + N(quad.Y1) + " " + N(quad.X) + " " + N(quad.Y),
            PathCommand.ArcTo arc => "A " + N(arc.RadiusX) + " " + N(arc.RadiusY) + " " + N(arc.Rotation) + " " + (arc.LargeArc ? "1" : "0") + " "
                + (arc.Sweep ? "1" : "0") + " " + N(arc.X) + " " + N(arc.Y),
            PathCommand.Close => "Z",
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };

        private static string N(Milli value) => value.Thousandths.ToString(CultureInfo.InvariantCulture);
    }
}
