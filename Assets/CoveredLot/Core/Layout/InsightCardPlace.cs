using System;
using PuzzleCore;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where the card that teaches Insight stands on the play screen (Q229; docs/design-q198/pick/notes-insight.md, "How the
    /// windows differ"), in whole panel units: never on Insight's own plate, which stays lit under it. On a phone or a tall
    /// window it stands over that plate. On a square window it stands in the middle, so that a fold down the window runs
    /// between its plates, and on one held sideways its plates begin under the fold across it. On a wide window it lies over
    /// the lot.
    /// </summary>
    public readonly struct InsightCardPlace
    {
        /// <summary>The card's width on a phone, on a tall window and on a large one that has room for it.</summary>
        private const int OnAPhone = 328;
        private const int OnATallWindow = 400;
        private const int OnALargeWindow = 680;

        /// <summary>What a large window keeps free at the card's sides.</summary>
        private const int AtTheSides = 12;

        /// <summary>From the card's foot down to the plate, whose badge stands 7 units out of it.</summary>
        private const int OverThePlate = 38;

        private const int UnderTheFold = 12;
        private const int HeightOfItsPlates = 73;
        private const int HalfALargeCard = 186;

        private InsightCardPlace(int left, int width, int foot)
        {
            Left = new HorizontalPanelUnits(left);
            Width = new HorizontalPanelUnits(width);
            Foot = new VerticalPanelUnits(foot);
        }

        public HorizontalPanelUnits Left { get; }

        public HorizontalPanelUnits Width { get; }

        /// <summary>Where the card ends, with the foot of its plates.</summary>
        public VerticalPanelUnits Foot { get; }

        /// <param name="screen">The play screen's size.</param>
        /// <param name="plate">Insight's plate on it, without its badge.</param>
        /// <param name="lot">The lot's band on it.</param>
        public static InsightCardPlace For(WindowShape shape, PanelSize screen, PanelRect plate, PanelRect lot)
        {
            int width = WidthOn(shape.Ticket, screen.Width.Value);
            int middle = shape.Ticket == TicketForm.Wide ? lot.X.Value + (lot.Size.Width.Value / 2) : screen.Width.Value / 2;
            int left = Math.Clamp(middle - (width / 2), AtTheSides, Math.Max(AtTheSides, screen.Width.Value - width - AtTheSides));
            int overThePlate = plate.Y.Value - OverThePlate;
            bool isBesideThePlate = left + width <= plate.X.Value || left >= plate.X.Value + plate.Size.Width.Value;
            int foot = isBesideThePlate ? FootOf(shape, screen, lot, overThePlate) : Math.Min(FootOf(shape, screen, lot, overThePlate), overThePlate);

            return new InsightCardPlace(left, width, foot);
        }

        private static int WidthOn(TicketForm ticket, int screen) => ticket switch
        {
            TicketForm.Phone or TicketForm.Split => OnAPhone,
            TicketForm.Tall => OnATallWindow,
            TicketForm.Square or TicketForm.Wide => Math.Min(OnALargeWindow, screen - (2 * AtTheSides)),
            _ => throw new ArgumentOutOfRangeException(nameof(ticket), ticket, "The card has no width for this window."),
        };

        /// <summary>Where the card would end if the plate were not in its way.</summary>
        private static int FootOf(WindowShape shape, PanelSize screen, PanelRect lot, int overThePlate) => shape.Ticket switch
        {
            TicketForm.Phone or TicketForm.Split or TicketForm.Tall => overThePlate,
            TicketForm.Square when shape.FoldsAcrossTheMiddle => (screen.Height.Value / 2) + UnderTheFold + HeightOfItsPlates,
            TicketForm.Square => screen.Height.Value * 7 / 10,
            TicketForm.Wide => lot.Y.Value + (lot.Size.Height.Value / 2) + HalfALargeCard,
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape.Ticket, "The card has no place on this window."),
        };
    }
}
