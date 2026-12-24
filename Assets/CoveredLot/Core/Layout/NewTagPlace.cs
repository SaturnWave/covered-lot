using System;
using PuzzleCore;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where the card for a new kind of tag stands on the play screen (Q234; docs/design-q198/pick/notes-tag.md, "How the windows
    /// differ"), in whole panel units. On a phone or a tall window it covers the lot and its list of tags, from the head of the
    /// screen down. On a square window it leaves the tag's row free over it, which stands at the list's head, or keeps a fold
    /// across the window between its heading and its title. On a wide window it lies over the middle of the lot, beside the list.
    /// </summary>
    public readonly struct NewTagPlace
    {
        private const int WidthOnAPhone = 328;
        private const int WidthOnATallWindow = 400;
        private const int WidthOnALargeWindow = 680;

        /// <summary>The card's height with its plate, which the sheet gives it: its print is the same size whatever the tag says.</summary>
        private const int HeightOnAPhone = 634;
        private const int HeightOnATallWindow = 713;
        private const int HeightOnALargeWindow = 401;

        /// <summary>From the head of the play screen's column down to the card.</summary>
        private const int UnderAPhonesHead = 4;
        private const int UnderATallWindowsHead = -2;

        /// <summary>From the foot of the row over the card down to it.</summary>
        private const int UnderTheRow = 27;

        /// <summary>From the card's head down to a fold across the window, and to the middle of the lot it lies over.</summary>
        private const int DownToTheFold = 60;
        private const int DownToTheMiddleOfTheLot = 210;

        private const int AtTheSides = 12;
        private const int AtTheFoot = 4;

        private NewTagPlace(int left, int width, int top)
        {
            Left = new HorizontalPanelUnits(left);
            Width = new HorizontalPanelUnits(width);
            Top = new VerticalPanelUnits(top);
        }

        public HorizontalPanelUnits Left { get; }

        public HorizontalPanelUnits Width { get; }

        public VerticalPanelUnits Top { get; }

        /// <param name="screen">The play screen's size.</param>
        /// <param name="insets">What the display's bars and cutouts take of it.</param>
        /// <param name="row">The row of tags that stays lit, at the head of the list; None where none does, or before its first layout.</param>
        /// <param name="lot">The lot's band on it.</param>
        public static NewTagPlace For(WindowShape shape, PanelSize screen, SafeInsets insets, Option<PanelRect> row, PanelRect lot)
        {
            int width = Math.Min(WidthOn(shape.Ticket), screen.Width.Value - (2 * AtTheSides));
            int middle = shape.Ticket == TicketForm.Wide ? MiddleOf(lot.X.Value, lot.Size.Width.Value) : screen.Width.Value / 2;
            int left = Math.Clamp(middle - (width / 2), AtTheSides, screen.Width.Value - width - AtTheSides);
            int lowest = screen.Height.Value - insets.Bottom.Value - AtTheFoot - HeightOn(shape.Ticket);
            int top = Math.Max(insets.Top.Value, Math.Min(lowest, TopOn(shape, screen, insets, row, lot)));

            return new NewTagPlace(left, width, top);
        }

        private static int WidthOn(TicketForm ticket) => ticket switch
        {
            TicketForm.Phone or TicketForm.Split => WidthOnAPhone,
            TicketForm.Tall => WidthOnATallWindow,
            TicketForm.Square or TicketForm.Wide => WidthOnALargeWindow,
            _ => throw new ArgumentOutOfRangeException(nameof(ticket), ticket, "The card has no width for this window."),
        };

        private static int HeightOn(TicketForm ticket) => ticket switch
        {
            TicketForm.Phone or TicketForm.Split => HeightOnAPhone,
            TicketForm.Tall => HeightOnATallWindow,
            TicketForm.Square or TicketForm.Wide => HeightOnALargeWindow,
            _ => throw new ArgumentOutOfRangeException(nameof(ticket), ticket, "The card has no height for this window."),
        };

        /// <summary>Where the card would begin if the window had room for it all.</summary>
        private static int TopOn(WindowShape shape, PanelSize screen, SafeInsets insets, Option<PanelRect> row, PanelRect lot) => shape.Ticket switch
        {
            TicketForm.Phone or TicketForm.Split => ColumnPadding.ForPlay(shape.Layout, insets).Top.Value + UnderAPhonesHead,
            TicketForm.Tall => ColumnPadding.ForPlay(shape.Layout, insets).Top.Value + UnderATallWindowsHead,
            TicketForm.Square when shape.FoldsAcrossTheMiddle => (screen.Height.Value / 2) - DownToTheFold,
            TicketForm.Square => row.TryGet(out PanelRect lit) ? lit.Y.Value + lit.Size.Height.Value + UnderTheRow : lot.Y.Value,
            TicketForm.Wide => MiddleOf(lot.Y.Value, lot.Size.Height.Value) - DownToTheMiddleOfTheLot,
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape.Ticket, "The card has no place on this window."),
        };

        private static int MiddleOf(int start, int length) => start + (length / 2);
    }
}
