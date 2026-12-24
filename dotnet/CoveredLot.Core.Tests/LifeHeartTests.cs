using System.Linq;
using CoveredLot.Core.Drawing;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The heart of a life (<see cref="LifeHeart"/>): lines and curves that the client can cut into points, on the icons' square,
    /// the same shape as the icon whose arcs it draws with curves.
    /// </summary>
    public sealed class LifeHeartTests
    {
        /// <summary>A thousandth of a unit, in which a path's numbers are written.</summary>
        private const int Unit = 1000;

        [Fact]
        public void The_heart_is_one_closed_outline_of_lines_and_curves()
        {
            ReadOnlyArray<PathCommand> path = LifeHeart.Path;

            Assert.IsType<PathCommand.MoveTo>(path[0]);
            Assert.IsType<PathCommand.Close>(path[path.Count - 1]);
            Assert.All(path.Skip(1).Take(path.Count - 2), command => Assert.True(command is PathCommand.LineTo or PathCommand.CubicTo, command.GetType().Name));
        }

        [Fact]
        public void It_lies_on_the_icons_square_and_reaches_as_far_as_the_icon_does()
        {
            var ends = LifeHeart.Path.Select(EndOf).Where(end => end.HasValue).Select(end => end!.Value).ToList();

            Assert.Equal(2 * Unit, ends.Min(end => end.X));
            Assert.Equal(22 * Unit, ends.Max(end => end.X));
            Assert.Equal(3 * Unit, ends.Min(end => end.Y));
            Assert.Equal(21 * Unit, ends.Max(end => end.Y));
        }

        /// <summary>The first of its twelve dashes begins on the way up from the tip, on the straight side from (12, 21) to (19, 14).</summary>
        [Fact]
        public void It_begins_on_the_straight_side_right_of_the_tip()
        {
            var start = Assert.IsType<PathCommand.MoveTo>(LifeHeart.Path[0]);

            Assert.Equal(33 * Unit, start.X.Thousandths + start.Y.Thousandths);
            Assert.InRange(start.X.Thousandths, 12 * Unit, 19 * Unit);
        }

        private static (int X, int Y)? EndOf(PathCommand command) => command switch
        {
            PathCommand.MoveTo move => (move.X.Thousandths, move.Y.Thousandths),
            PathCommand.LineTo line => (line.X.Thousandths, line.Y.Thousandths),
            PathCommand.CubicTo cubic => (cubic.X.Thousandths, cubic.Y.Thousandths),
            _ => null,
        };
    }
}
