using System;
using CoveredLot.Core.Catalogue;
using PuzzleCore;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The home's strip of level cells in a layout (Q180, design C's early home), in rows of four: one row on a phone or a
    /// tall window, the next level's cell the last, after the three levels before it (Q174); three rows on a square window
    /// and four on a wide one, the next level's cell after the six levels before it, as C draws Level 7 in the second row.
    /// Near the pack's start the strip starts at Level 1, and near its end it stops at the last level, so once every level
    /// is played it shows the last ones.
    /// </summary>
    public sealed class LevelStrip
    {
        /// <summary>The cells in a row of the strip.</summary>
        public const int RowLength = 4;

        private static readonly LevelStrip Narrow = new(rows: 1, before: 3);
        private static readonly LevelStrip Square = new(rows: 3, before: 6);
        private static readonly LevelStrip Wide = new(rows: 4, before: 6);

        /// <summary>How many levels' cells stand before the next level's.</summary>
        private readonly int _before;

        private LevelStrip(int rows, int before)
        {
            Rows = rows;
            _before = before;
        }

        /// <summary>The strip's rows.</summary>
        public int Rows { get; }

        /// <summary>The strip's cells.</summary>
        public int Cells => Rows * RowLength;

        /// <summary>The home's strip in this layout.</summary>
        public static LevelStrip Of(ScreenLayout layout) => layout switch
        {
            ScreenLayout.Column => Narrow,
            ScreenLayout.Square => Square,
            ScreenLayout.Wide => Wide,
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "The home has three layouts."),
        };

        /// <summary>
        /// The level of the strip's first cell, in a pack of this many levels with this level next, or with none next once
        /// every level is played.
        /// </summary>
        public LevelNumber First(Option<LevelNumber> next, int levels)
        {
            int nextNumber = next.TryGet(out LevelNumber level) ? level.Value : levels + 1;
            return new LevelNumber(Math.Max(1, Math.Min(nextNumber - _before, levels - (Cells - 1))));
        }
    }
}
