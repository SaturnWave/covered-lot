using System;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// A window's form, its orientation, and the layout of the home and play screens they call for (Q174), worked out from
    /// the panel's size in its own units as the Q173 designs' kit works them out from the browser's window: a phone at most
    /// 480 units wide, a tall window narrower than 4:5, a square one up to 5:4 and a wide one beyond. The ratios are
    /// compared in whole numbers, as Core computes no floating point.
    /// </summary>
    public readonly struct WindowShape
    {
        /// <summary>The widest window, in panel units, that the designs lay out as a phone.</summary>
        public const int WidestPhone = 480;

        /// <summary>
        /// The band down the middle of a square window held upright that design B keeps text and buttons off (Q174): such a
        /// window can be a foldable's inner screen, whose fold runs there.
        /// </summary>
        public const int FoldBand = 24;

        /// <summary>The narrowest phone window, in panel units, that the tickets are printed a little wider for (Q199).</summary>
        public const int RoomyPhone = 380;

        private WindowShape(WindowForm form, WindowOrientation orientation, TicketForm ticket)
        {
            Form = form;
            Orientation = orientation;
            Ticket = ticket;
        }

        /// <summary>A phone held upright: the shape the screens are laid out for until the host tells them their window's.</summary>
        public static WindowShape PhoneUpright { get; } = new WindowShape(WindowForm.Phone, WindowOrientation.Upright, TicketForm.Phone);

        public WindowForm Form { get; }

        public WindowOrientation Orientation { get; }

        /// <summary>The size the paper tickets are printed in for this window (Q199).</summary>
        public TicketForm Ticket { get; }

        /// <summary>
        /// The layout of the home and play screens in this window, by the window's shape (Q174): design A's column on the
        /// phone and tall forms, design B on the square and wide ones. Q175 asks whether the inner screen's narrow windows,
        /// half of it in a split, follow the device instead.
        /// </summary>
        public ScreenLayout Layout => Form switch
        {
            WindowForm.Phone or WindowForm.Tall => ScreenLayout.Column,
            WindowForm.Square => ScreenLayout.Square,
            WindowForm.Wide => ScreenLayout.Wide,
            _ => throw new ArgumentOutOfRangeException(nameof(Form), Form, "A window has one of four forms."),
        };

        /// <summary>
        /// Whether the window may be a foldable's inner screen held upright, whose fold runs down its middle: a square window,
        /// upright (Q174).
        /// </summary>
        public bool FoldsDownTheMiddle => Form == WindowForm.Square && Orientation == WindowOrientation.Upright;

        /// <summary>
        /// Whether the window may be a foldable's inner screen held sideways, whose fold runs across its middle: a square
        /// window, sideways (Q199).
        /// </summary>
        public bool FoldsAcrossTheMiddle => Form == WindowForm.Square && Orientation == WindowOrientation.Sideways;

        /// <summary>The shape of a window whose panel has this size.</summary>
        public static WindowShape Of(PanelSize window)
        {
            int width = window.Width.Value;
            int height = window.Height.Value;
            var orientation = width < height ? WindowOrientation.Upright : WindowOrientation.Sideways;
            WindowForm form = FormOf(width, height);
            return new WindowShape(form, orientation, TicketIn(form, width));
        }

        /// <summary>Whether the other shape has the same form, the same orientation and the same tickets.</summary>
        public bool Matches(WindowShape other) => Form == other.Form && Orientation == other.Orientation && Ticket == other.Ticket;

        private static TicketForm TicketIn(WindowForm form, int width) => form switch
        {
            WindowForm.Phone => width < RoomyPhone ? TicketForm.Phone : TicketForm.Split,
            WindowForm.Tall => TicketForm.Tall,
            WindowForm.Square => TicketForm.Square,
            WindowForm.Wide => TicketForm.Wide,
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "A window has one of four forms."),
        };

        private static WindowForm FormOf(int width, int height)
        {
            bool narrowerThanFourToFive = 5L * width < 4L * height;
            bool atMostFiveToFour = 4L * width <= 5L * height;
            return width <= WidestPhone ? WindowForm.Phone
                : narrowerThanFourToFive ? WindowForm.Tall
                : atMostFiveToFour ? WindowForm.Square
                : WindowForm.Wide;
        }
    }
}
