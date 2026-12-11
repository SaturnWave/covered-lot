using System;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The padding of the home and play screens' columns in each layout (Q174; docs/design-q173/A and B), in panel units,
    /// with the display's safe area inside it: design A's play screen keeps today's 30 units for the status bar, or the top
    /// inset if that is larger, the insets alone at its sides and 22 units over the bottom inset; A's home stands 4 units
    /// under the top inset, 16 in from the side insets and 22 over the bottom one; design B keeps a margin over every inset,
    /// 12 at the top and the foot of a square window's play screen and 16 everywhere else. The other screens keep their
    /// 360-unit column (<c>ScreenColumns.Pad</c>).
    /// </summary>
    public readonly struct ColumnPadding
    {
        /// <summary>The room the design leaves for the status bar over design A's play screen, at least.</summary>
        public const int StatusBar = 30;

        /// <summary>The room the design leaves under design A's screens for the home indicator, over the bottom inset.</summary>
        public const int HomeIndicator = 22;

        private ColumnPadding(VerticalPanelUnits top, HorizontalPanelUnits left, VerticalPanelUnits bottom, HorizontalPanelUnits right)
        {
            Top = top;
            Left = left;
            Bottom = bottom;
            Right = right;
        }

        public VerticalPanelUnits Top { get; }

        public HorizontalPanelUnits Left { get; }

        public VerticalPanelUnits Bottom { get; }

        public HorizontalPanelUnits Right { get; }

        /// <summary>The play screen's padding in this layout, with these insets inside it.</summary>
        public static ColumnPadding ForPlay(ScreenLayout layout, SafeInsets insets) => layout switch
        {
            ScreenLayout.Column => new ColumnPadding(
                new VerticalPanelUnits(Math.Max(StatusBar, insets.Top.Value)),
                insets.Left,
                new VerticalPanelUnits(HomeIndicator + insets.Bottom.Value),
                insets.Right),
            ScreenLayout.Square => Around(insets, ends: 12, sides: 16),
            ScreenLayout.Wide => Around(insets, ends: 16, sides: 16),
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "The screens have three layouts."),
        };

        /// <summary>The home screen's padding in this layout, with these insets inside it.</summary>
        public static ColumnPadding ForHome(ScreenLayout layout, SafeInsets insets) => layout switch
        {
            ScreenLayout.Column => new ColumnPadding(
                new VerticalPanelUnits(4 + insets.Top.Value),
                new HorizontalPanelUnits(16 + insets.Left.Value),
                new VerticalPanelUnits(HomeIndicator + insets.Bottom.Value),
                new HorizontalPanelUnits(16 + insets.Right.Value)),
            ScreenLayout.Square or ScreenLayout.Wide => Around(insets, ends: 16, sides: 16),
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "The screens have three layouts."),
        };

        /// <summary>A margin over every inset: this many units at the top and the foot, and this many at the sides.</summary>
        private static ColumnPadding Around(SafeInsets insets, int ends, int sides) => new ColumnPadding(
            new VerticalPanelUnits(ends + insets.Top.Value),
            new HorizontalPanelUnits(sides + insets.Left.Value),
            new VerticalPanelUnits(ends + insets.Bottom.Value),
            new HorizontalPanelUnits(sides + insets.Right.Value));
    }
}
