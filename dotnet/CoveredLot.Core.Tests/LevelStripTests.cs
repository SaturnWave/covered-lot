using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Layout;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The home's strip of level cells in each layout (Q180, design C's early home): a row of four on a phone, ending at the
    /// next level; three rows on a square window and four on a wide one, the next level after the six before it, as C draws
    /// Level 7; starting at Level 1 near the pack's start, and stopping at its last level near its end and once every level
    /// is played.
    /// </summary>
    public sealed class LevelStripTests
    {
        [Theory]
        [InlineData(ScreenLayout.Column, 1, 4)]
        [InlineData(ScreenLayout.Square, 3, 12)]
        [InlineData(ScreenLayout.Wide, 4, 16)]
        public void The_strip_holds_rows_of_four(ScreenLayout layout, int rows, int cells)
        {
            LevelStrip strip = LevelStrip.Of(layout);

            Assert.Equal(new[] { rows, cells }, new[] { strip.Rows, strip.Cells });
        }

        /// <summary>A next level of 0 stands for none: every level is played.</summary>
        [Theory]
        [InlineData(ScreenLayout.Column, 1, 91, 1)]
        [InlineData(ScreenLayout.Column, 5, 91, 2)]
        [InlineData(ScreenLayout.Column, 7, 91, 4)]
        [InlineData(ScreenLayout.Column, 91, 91, 88)]
        [InlineData(ScreenLayout.Column, 0, 91, 88)]
        [InlineData(ScreenLayout.Square, 5, 91, 1)]
        [InlineData(ScreenLayout.Square, 7, 91, 1)]
        [InlineData(ScreenLayout.Square, 13, 91, 7)]
        [InlineData(ScreenLayout.Square, 85, 91, 79)]
        [InlineData(ScreenLayout.Square, 91, 91, 80)]
        [InlineData(ScreenLayout.Square, 0, 91, 80)]
        [InlineData(ScreenLayout.Wide, 7, 91, 1)]
        [InlineData(ScreenLayout.Wide, 20, 91, 14)]
        [InlineData(ScreenLayout.Wide, 0, 91, 76)]
        [InlineData(ScreenLayout.Square, 2, 3, 1)]
        public void The_strip_starts_before_the_next_level_and_stops_at_the_pack_s_last(ScreenLayout layout, int next, int levels, int first)
        {
            Option<LevelNumber> nextLevel = next > 0 ? Option.Some(new LevelNumber(next)) : Option.None<LevelNumber>();

            Assert.Equal(first, LevelStrip.Of(layout).First(nextLevel, levels).Value);
        }
    }
}
