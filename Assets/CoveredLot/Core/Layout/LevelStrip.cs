using System;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using PuzzleCore;

namespace CoveredLot.Core.Layout
{
    /// <summary>Which way the home's strip of level cells slides under a finger (Q181). Closed set.</summary>
    public enum StripSlide
    {
        /// <summary>One row of four, sideways a cell at a time: on a phone or a tall window, the folded phone's cover screen.</summary>
        Sideways,

        /// <summary>Rows of four, up and down a row at a time: on a square or a wide window, the open phone's inner screen.</summary>
        UpAndDown,
    }

    /// <summary>
    /// How far the home's strip has slid from its first level: by cells on a sideways strip, by rows on one that slides up and
    /// down, from 0 to its levels' <see cref="StripLevels.Last"/>.
    /// </summary>
    public readonly struct StripStep : IEquatable<StripStep>
    {
        public StripStep(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "A strip slides no further back than its first level.");
            }

            Value = value;
        }

        public int Value { get; }

        public static bool operator ==(StripStep left, StripStep right) => left.Equals(right);

        public static bool operator !=(StripStep left, StripStep right) => !left.Equals(right);

        public bool Equals(StripStep other) => Value == other.Value;

        public override bool Equals(object? obj) => obj is StripStep other && Equals(other);

        public override int GetHashCode() => Value;

        public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The home's strip of level cells in a layout (Q180, design C's early home), which slides under a finger (Q181). On a
    /// phone or a tall window it shows one row of four and slides sideways a cell at a time, opening with the next level's
    /// cell the last, after the three levels before it (Q174). On a square window it shows three rows of four and on a wide
    /// one four, and slides up and down a row at a time, opening with the next level's row the second, as C draws Level 7
    /// in the second row. Near the pack's start it opens at Level 1, near its end at the last level, and once every level
    /// is played at the last ones. Under the Daily Lot's ticket (Q199) its cells are lower, and a square window shows two
    /// rows of them, so that the menu has room for the ticket clear of a fold across the window's middle.
    /// </summary>
    public sealed class LevelStrip
    {
        /// <summary>The cells in a row of the strip.</summary>
        public const int RowLength = 4;

        /// <summary>A cell's height, base and all, as designs A and C have it.</summary>
        private static readonly VerticalPanelUnits UsualCell = new(67);

        /// <summary>A cell's height under the Daily Lot's ticket, as the picked design's home has it (docs/design-q198/pick/home.css).</summary>
        private static readonly VerticalPanelUnits LowerCell = new(61);

        private static readonly LevelStrip Narrow = new(StripSlide.Sideways, rows: 1, UsualCell);
        private static readonly LevelStrip Square = new(StripSlide.UpAndDown, rows: 3, UsualCell);
        private static readonly LevelStrip Wide = new(StripSlide.UpAndDown, rows: 4, UsualCell);
        private static readonly LevelStrip NarrowUnderATicket = new(StripSlide.Sideways, rows: 1, LowerCell);
        private static readonly LevelStrip SquareUnderATicket = new(StripSlide.UpAndDown, rows: 2, LowerCell);
        private static readonly LevelStrip WideUnderATicket = new(StripSlide.UpAndDown, rows: 4, LowerCell);

        private LevelStrip(StripSlide slide, int rows, VerticalPanelUnits cellHeight)
        {
            Slide = slide;
            Rows = rows;
            CellHeight = cellHeight;
            (CellsPerStep, StepsShown, StepsBeforeNext) = slide switch
            {
                StripSlide.Sideways => (1, RowLength, RowLength - 1),
                StripSlide.UpAndDown => (RowLength, rows, 1),
                _ => throw new ArgumentOutOfRangeException(nameof(slide), slide, "A strip slides one of two ways."),
            };
        }

        public StripSlide Slide { get; }

        /// <summary>The rows the strip shows at rest.</summary>
        public int Rows { get; }

        /// <summary>A cell's height, with its base.</summary>
        public VerticalPanelUnits CellHeight { get; }

        /// <summary>The cells the strip shows at rest.</summary>
        public int Cells => Rows * RowLength;

        /// <summary>The cells the strip lays out: those it shows at rest, then the cell or the row that comes in as it slides.</summary>
        public int Slots => (StepsShown + 1) * CellsPerStep;

        /// <summary>The cells a step passes: one sideways, a row up and down.</summary>
        internal int CellsPerStep { get; }

        /// <summary>The steps the strip shows at rest: four cells sideways, its rows up and down.</summary>
        internal int StepsShown { get; }

        /// <summary>The steps shown before the next level's when the strip opens: three cells sideways, a row up and down.</summary>
        internal int StepsBeforeNext { get; }

        /// <summary>The home's strip in this layout.</summary>
        public static LevelStrip Of(ScreenLayout layout) => layout switch
        {
            ScreenLayout.Column => Narrow,
            ScreenLayout.Square => Square,
            ScreenLayout.Wide => Wide,
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "The home has three layouts."),
        };

        /// <summary>The home's strip in this layout under the Daily Lot's ticket.</summary>
        public static LevelStrip UnderATicket(ScreenLayout layout) => layout switch
        {
            ScreenLayout.Column => NarrowUnderATicket,
            ScreenLayout.Square => SquareUnderATicket,
            ScreenLayout.Wide => WideUnderATicket,
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "The home has three layouts."),
        };

        /// <summary>The strip over a pack of this many levels.</summary>
        public StripLevels Over(int levels) => new(this, levels);
    }

    /// <summary>The home's strip over a pack's levels (Q181): how far it slides, where it opens, and the level in each of its slots.</summary>
    public sealed class StripLevels
    {
        private readonly LevelStrip _strip;
        private readonly int _levels;

        internal StripLevels(LevelStrip strip, int levels)
        {
            if (levels < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(levels), levels, "A pack holds no fewer than no levels.");
            }

            _strip = strip;
            _levels = levels;
            int steps = (levels + strip.CellsPerStep - 1) / strip.CellsPerStep;
            Last = new StripStep(Math.Max(0, steps - strip.StepsShown));
        }

        /// <summary>The furthest step: the one that shows the pack's last level last; 0 when every level shows at once.</summary>
        public StripStep Last { get; }

        /// <summary>The step the strip opens at with this level next, or with none next once every level is played.</summary>
        public StripStep StartFor(Option<LevelNumber> next)
        {
            if (!next.TryGet(out LevelNumber level))
            {
                return Last;
            }

            int stepOfNext = (level.Value - 1) / _strip.CellsPerStep;
            return new StripStep(Math.Max(0, Math.Min(stepOfNext - _strip.StepsBeforeNext, Last.Value)));
        }

        /// <summary>
        /// The level in this slot at this step, its slots counted along the rows: sideways the cells from the left, up and down
        /// the first row's four from the left, then the next row's. None for a slot past the pack's last level.
        /// </summary>
        public Option<LevelNumber> At(StripStep step, int slot)
        {
            if (slot < 0 || slot >= _strip.Slots)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "The strip has no such slot.");
            }

            int level = ((step.Value + (slot / _strip.CellsPerStep)) * _strip.CellsPerStep) + (slot % _strip.CellsPerStep) + 1;
            return level <= _levels ? Option.Some(new LevelNumber(level)) : Option.None<LevelNumber>();
        }
    }
}
