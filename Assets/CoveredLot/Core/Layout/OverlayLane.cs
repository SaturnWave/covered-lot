using System;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The lane the play screen's toast and cards stand in, as its margins from the screen's sides (Q174): the whole width
    /// on a phone; on a wider window, in either design, as wide as the phone's column, so a card keeps the width the design
    /// gives it, centred over the lot as far as the screen allows. Upright on the inner screen the fold runs down the
    /// middle, and the lane keeps to the lot's side of the fold's band, as the home's hero and attract lot do, where that
    /// side has room for it.
    /// </summary>
    public readonly struct OverlayLane
    {
        /// <summary>The phone column's width, which the cards keep on a wider window.</summary>
        public const int PhoneColumn = 360;

        private OverlayLane(int left, int right)
        {
            Left = new HorizontalPanelUnits(left);
            Right = new HorizontalPanelUnits(right);
        }

        /// <summary>The lane's margin from the screen's left side.</summary>
        public HorizontalPanelUnits Left { get; }

        /// <summary>The lane's margin from the screen's right side.</summary>
        public HorizontalPanelUnits Right { get; }

        /// <summary>The lane on a screen of this shape and width, with the lot laid out in this band.</summary>
        public static OverlayLane For(WindowShape shape, HorizontalPanelUnits screen, PanelRect lot)
        {
            int width = screen.Value;
            if (width <= PhoneColumn)
            {
                return new OverlayLane(0, 0);
            }

            int centre = lot.X.Value + (lot.Size.Width.Value / 2);
            int left = Math.Clamp(centre - (PhoneColumn / 2), 0, width - PhoneColumn);
            if (shape.FoldsDownTheMiddle)
            {
                left = BesideTheFold(width, centre, left);
            }

            return new OverlayLane(left, width - left - PhoneColumn);
        }

        /// <summary>
        /// The lane's left margin, moved if need be to the lot's side of the fold's band down the screen's middle, where that
        /// side is wide enough for the lane; otherwise as it was.
        /// </summary>
        private static int BesideTheFold(int width, int centre, int left)
        {
            int middle = width / 2;
            int bandLeft = middle - (WindowShape.FoldBand / 2);
            int bandRight = middle + (WindowShape.FoldBand / 2);
            if (centre < middle)
            {
                return bandLeft >= PhoneColumn ? Math.Min(left, bandLeft - PhoneColumn) : left;
            }

            return width - bandRight >= PhoneColumn ? Math.Max(left, bandRight) : left;
        }
    }
}
