using System;
using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where the fail card with its rescues stands on the play screen (Q234; docs/design-q198/pick/notes-fail.md, "Where the
    /// card stands"), in whole panel units: never on the full bays that ended the level, which stay lit. On a tall window it
    /// ends just over the PAR flag. On an open window its choices stand in one row, clear of the fold, and over the lot on a
    /// wide one.
    /// </summary>
    public sealed class FailCardPlace
    {
        /// <summary>The free retry and one rescue: a card of the phone's size on every open window.</summary>
        private const int TwoChoices = 2;

        /// <summary>From the card's foot down to the bays' band, whose PAR flag stands a unit into it.</summary>
        private const int OverTheBays = 6;

        /// <summary>The same on the open upright window, where the line of the free bays lies between the two.</summary>
        private const int OverTheBaysLine = 29;

        /// <summary>How far over a fold across the window the card begins, so that its words end over it and its choices begin under it.</summary>
        private const int OverTheFold = 94;
        private const int OverTheFoldWithTwo = 72;

        private const int HeightOnAWideWindow = 349;
        private const int HeightWithTwo = 299;

        /// <summary>From the lane of the phone's cards to a card of the phone's width in it.</summary>
        private const int IntoTheLane = (OverlayLane.PhoneColumn - 328) / 2;

        private const int AtTheSides = 8;

        private FailCardPlace(FailCardForm form, int left, int underTheWords, Option<VerticalPanelUnits> top, Option<VerticalPanelUnits> foot)
        {
            Form = form;
            Left = new HorizontalPanelUnits(left);
            Width = new HorizontalPanelUnits(WidthOf(form));
            UnderTheWords = new VerticalPanelUnits(underTheWords);
            Top = top;
            Foot = foot;
        }

        public FailCardForm Form { get; }

        public HorizontalPanelUnits Left { get; }

        public HorizontalPanelUnits Width { get; }

        /// <summary>From the card's words down to its choices.</summary>
        public VerticalPanelUnits UnderTheWords { get; }

        /// <summary>Where the card begins; None where it goes by its foot.</summary>
        public Option<VerticalPanelUnits> Top { get; }

        /// <summary>Where the card ends; None where it goes by its top.</summary>
        public Option<VerticalPanelUnits> Foot { get; }

        /// <param name="choices">The choices on the card, the free retry among them.</param>
        /// <param name="screen">The play screen's size.</param>
        /// <param name="lot">The level's lot as it is laid out on it.</param>
        /// <param name="bays">The bays' band.</param>
        public static FailCardPlace For(WindowShape shape, int choices, PanelSize screen, LotGeometry lot, PanelRect bays)
        {
            bool hasTwo = choices <= TwoChoices;
            int fold = screen.Height.Value / 2;
            int inTheLane = OverlayLane.For(shape, screen.Width, lot.Lot).Left.Value + IntoTheLane;

            return shape.Ticket switch
            {
                TicketForm.Phone => EndingAt(bays.Y.Value - OverTheBays, FailCardForm.Phone, screen),
                TicketForm.Split => EndingAt(bays.Y.Value - OverTheBays, FailCardForm.Split, screen),
                TicketForm.Tall => EndingAt(bays.Y.Value - OverTheBays, FailCardForm.Tall, screen),
                TicketForm.Square when shape.FoldsAcrossTheMiddle => hasTwo
                    ? BeginningAt(fold - OverTheFoldWithTwo, FailCardForm.Phone, inTheLane, underTheWords: 16)
                    : BeginningAt(fold - OverTheFold, FailCardForm.Sideways, InTheMiddle(FailCardForm.Sideways, screen.Width.Value / 2, screen), underTheWords: 16),
                TicketForm.Square => hasTwo
                    ? new FailCardPlace(FailCardForm.Phone, inTheLane, 10, Option.None<VerticalPanelUnits>(), At(bays.Y.Value - OverTheBaysLine))
                    : new FailCardPlace(FailCardForm.Upright, InTheMiddle(FailCardForm.Upright, screen.Width.Value / 2, screen), 19, Option.None<VerticalPanelUnits>(), At(bays.Y.Value - OverTheBaysLine)),
                TicketForm.Wide => hasTwo
                    ? BeginningAt(MiddleOf(lot) - (HeightWithTwo / 2), FailCardForm.Phone, inTheLane, underTheWords: 10)
                    : BeginningAt(UnderARow(MiddleOf(lot) - (HeightOnAWideWindow / 2), lot), FailCardForm.Wide, InTheMiddle(FailCardForm.Wide, lot.Lot.X.Value + (lot.Lot.Size.Width.Value / 2), screen), underTheWords: 19),
                _ => throw new ArgumentOutOfRangeException(nameof(shape), shape.Ticket, "The card has no place on this window."),
            };
        }

        private static FailCardPlace EndingAt(int foot, FailCardForm form, PanelSize screen) =>
            new(form, InTheMiddle(form, screen.Width.Value / 2, screen), underTheWords: 10, Option.None<VerticalPanelUnits>(), At(foot));

        private static FailCardPlace BeginningAt(int top, FailCardForm form, int left, int underTheWords) =>
            new(form, left, underTheWords, At(top), Option.None<VerticalPanelUnits>());

        private static Option<VerticalPanelUnits> At(int height) => Option.Some(new VerticalPanelUnits(height));

        private static int WidthOf(FailCardForm form) => form switch
        {
            FailCardForm.Phone => 328,
            FailCardForm.Split => 364,
            FailCardForm.Tall => 400,
            FailCardForm.Upright => 724,
            FailCardForm.Sideways => 772,
            FailCardForm.Wide => 692,
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The card has no width in this form."),
        };

        /// <summary>The card's left edge when its middle is there, as far as it stays inside the screen.</summary>
        private static int InTheMiddle(FailCardForm form, int middle, PanelSize screen)
        {
            int width = WidthOf(form);

            return Math.Clamp(middle - (width / 2), AtTheSides, Math.Max(AtTheSides, screen.Width.Value - width - AtTheSides));
        }

        private static int MiddleOf(LotGeometry lot) => lot.Lot.Y.Value + (lot.Lot.Size.Height.Value / 2);

        /// <summary>A unit under the foot of the lot's row that is nearest to this height: no strip of a vehicle looks out over the card.</summary>
        private static int UnderARow(int top, LotGeometry lot)
        {
            int rows = lot.Lot.Size.Height.Value / lot.Cell;
            int foot = Enumerable.Range(0, rows + 1).Select(row => lot.Lot.Y.Value + (row * lot.Cell)).OrderBy(each => Math.Abs(each - top)).First();

            return foot + 1;
        }
    }
}
