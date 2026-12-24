using System;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// How large the screens' panel draws its units in a window: so many of the window's pixels for so many units, a fraction,
    /// as Core computes no floating point. Every window holds the design's phone whole, 360 x 800 units. Beside that, each
    /// shape of window (<see cref="WindowShape"/>) was drawn in one window (Q199), and every other window of the shape has at
    /// least that one's room: its width in a column, which takes the height as it comes, and the room it had clear of the
    /// display's bars where the page lies open. So whatever fits the drawn window fits them all: a narrower one shows the same
    /// page smaller, with more ground around it.
    /// </summary>
    public readonly struct PanelScale
    {
        private static readonly PanelSize Phone = Room(360, 800);

        /// <summary>The widths of the two other windows with a column: half of a foldable's inner screen, and a tablet held upright.</summary>
        private static readonly HorizontalPanelUnits Split = new HorizontalPanelUnits(396);
        private static readonly HorizontalPanelUnits Tall = new HorizontalPanelUnits(500);

        /// <summary>The room clear of the bars in the windows with an open page: a foldable's inner screen held upright and sideways, and a tablet held sideways.</summary>
        private static readonly PanelSize SquareUpright = Room(772, 748);
        private static readonly PanelSize SquareSideways = Room(829, 748);
        private static readonly PanelSize Wide = Room(1280, 760);

        private PanelScale(int pixels, int units)
        {
            Pixels = pixels;
            Units = units;
        }

        /// <summary>How many of the window's pixels <see cref="Units"/> of the panel's units take.</summary>
        public int Pixels { get; }

        /// <summary>How many of the panel's units <see cref="Pixels"/> of the window's pixels hold.</summary>
        public int Units { get; }

        /// <summary>The largest units for a window of this size, of which the display leaves this area clear of its bars and cut-outs.</summary>
        public static PanelScale For(PixelSize window, PixelRect safeArea)
        {
            if (IsEmpty(window))
            {
                return new PanelScale(1, 1);
            }

            PixelSize clear = IsEmpty(safeArea.Size) ? window : safeArea.Size;
            PanelScale scale = Holding(Phone, window);
            PanelScale roomy = scale.AtMost(AsDrawn(scale.ShapeOf(window), window, clear));

            // Counting whole units can put a window on the other side of the border between two shapes, once its units are
            // smaller: they are right when the shape they give it has its room.
            while (roomy.IsSmallerThan(scale))
            {
                scale = roomy;
                roomy = scale.AtMost(AsDrawn(scale.ShapeOf(window), window, clear));
            }

            return scale;
        }

        /// <summary>The size of the panel in this window, in whole units.</summary>
        public PanelSize PanelOf(PixelSize window) => Room(UnitsIn(window.Width.Value), UnitsIn(window.Height.Value));

        /// <summary>What the display's bars and cut-outs take of the panel in this window.</summary>
        public SafeInsets InsetsOf(PixelSize window, PixelRect safeArea) => SafeInsets.ToPanel(window, safeArea, PanelOf(window));

        /// <summary>The largest units that give a window of this shape the room of the one it was drawn in.</summary>
        private static PanelScale AsDrawn(WindowShape shape, PixelSize window, PixelSize clear) => shape.Ticket switch
        {
            TicketForm.Phone => Across(Phone.Width, window),
            TicketForm.Split => Across(Split, window),
            TicketForm.Tall => Across(Tall, window),
            TicketForm.Square => Holding(shape.FoldsDownTheMiddle ? SquareUpright : SquareSideways, clear),
            TicketForm.Wide => Holding(Wide, clear),
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape.Ticket, "A window has one of five forms of the tickets."),
        };

        /// <summary>The largest units with this many across these pixels.</summary>
        private static PanelScale Across(HorizontalPanelUnits width, PixelSize pixels) => new PanelScale(pixels.Width.Value, width.Value);

        /// <summary>The largest units with this room in these pixels.</summary>
        private static PanelScale Holding(PanelSize room, PixelSize pixels) =>
            Across(room.Width, pixels).AtMost(new PanelScale(pixels.Height.Value, room.Height.Value));

        private static PanelSize Room(int width, int height) => new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(height));

        private static bool IsEmpty(PixelSize size) => size.Width.Value == 0 || size.Height.Value == 0;

        private WindowShape ShapeOf(PixelSize window) => WindowShape.Of(PanelOf(window));

        private int UnitsIn(int pixels) => (int)((long)pixels * Units / Pixels);

        private PanelScale AtMost(PanelScale other) => other.IsSmallerThan(this) ? other : this;

        private bool IsSmallerThan(PanelScale other) => (long)Pixels * other.Units < (long)other.Pixels * Units;
    }
}
