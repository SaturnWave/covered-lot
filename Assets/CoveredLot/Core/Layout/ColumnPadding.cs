using System;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The padding of the home and play screens' columns in each layout (Q174; docs/design-q173/A, B and C), in panel units,
    /// with the display's safe area inside it: design A's play screen keeps today's 30 units for the status bar, or the top
    /// inset if that is larger, the insets alone at its sides and 22 units over the bottom inset; A's home stands 4 units
    /// under the top inset, 16 in from the side insets and 22 over the bottom one; design B's play screen keeps a margin
    /// over every inset, 12 at the top and the foot of a square window and 16 everywhere else; design C's home on a square
    /// or wide window (Q180) stands 10 units under the top inset and 16 over the bottom one, 16 in from the sides on a
    /// square window and 22 on a wide one. The other screens keep their 360-unit column (<c>ScreenColumns.Pad</c>).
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
            ScreenLayout.Square => UnderTheBar(insets, sides: 16),
            ScreenLayout.Wide => UnderTheBar(insets, sides: 22),
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "The screens have three layouts."),
        };

        /// <summary>
        /// The padding of the screens drawn as tickets (Q199), the same in every window, with these insets inside it: 4 units
        /// under the top inset, 16 over the bottom one and 16 in from the sides.
        /// </summary>
        public static ColumnPadding ForTicket(SafeInsets insets) => new ColumnPadding(
            new VerticalPanelUnits(4 + insets.Top.Value),
            new HorizontalPanelUnits(16 + insets.Left.Value),
            new VerticalPanelUnits(16 + insets.Bottom.Value),
            new HorizontalPanelUnits(16 + insets.Right.Value));

        /// <summary>
        /// The padding of the page of a duel's replay (Q199; docs/design-q198/pick/replay.css), with these insets inside it: on a
        /// phone the play screen's 30 units for the status bar, or the top inset if that is larger, and elsewhere 10 under the
        /// top inset; 22 over the bottom one where the lot lies over the page's foot, 10 on a square window and 16 on a wide
        /// one; and in from the sides 8 on a phone, 16 on a tall window, 22 on a wide one, and on a square one 16, or 10 held
        /// upright.
        /// </summary>
        public static ColumnPadding ForReplay(WindowShape window, SafeInsets insets)
        {
            return window.Ticket switch
            {
                TicketForm.Phone or TicketForm.Split => In(Math.Max(StatusBar, insets.Top.Value), foot: HomeIndicator, sides: 8),
                TicketForm.Tall => In(UnderTheInset(), foot: HomeIndicator, sides: 16),
                TicketForm.Square => In(UnderTheInset(), foot: 10, sides: window.FoldsDownTheMiddle ? 10 : 16),
                TicketForm.Wide => In(UnderTheInset(), foot: 16, sides: 22),
                _ => throw new ArgumentOutOfRangeException(nameof(window), window.Ticket, "The page of a replay has no layout for this form."),
            };

            int UnderTheInset() => 10 + insets.Top.Value;

            ColumnPadding In(int top, int foot, int sides) => new ColumnPadding(
                new VerticalPanelUnits(top),
                new HorizontalPanelUnits(sides + insets.Left.Value),
                new VerticalPanelUnits(foot + insets.Bottom.Value),
                new HorizontalPanelUnits(sides + insets.Right.Value));
        }

        /// <summary>Design C's home (Q180): 10 units under the top inset, 16 over the bottom one, and this many in from the sides.</summary>
        private static ColumnPadding UnderTheBar(SafeInsets insets, int sides) => new ColumnPadding(
            new VerticalPanelUnits(10 + insets.Top.Value),
            new HorizontalPanelUnits(sides + insets.Left.Value),
            new VerticalPanelUnits(16 + insets.Bottom.Value),
            new HorizontalPanelUnits(sides + insets.Right.Value));

        /// <summary>A margin over every inset: this many units at the top and the foot, and this many at the sides.</summary>
        private static ColumnPadding Around(SafeInsets insets, int ends, int sides) => new ColumnPadding(
            new VerticalPanelUnits(ends + insets.Top.Value),
            new HorizontalPanelUnits(sides + insets.Left.Value),
            new VerticalPanelUnits(ends + insets.Bottom.Value),
            new HorizontalPanelUnits(sides + insets.Right.Value));
    }
}
