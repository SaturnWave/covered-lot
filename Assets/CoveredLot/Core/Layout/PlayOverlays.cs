using System;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where the play screen's overlays stand (Covered Lot v2: the prototype's startLevel), in whole panel units from the
    /// play screen's top-left corner, from the lot band and the bays band as laid out: a toast 14 units into the lot band;
    /// the fail card 120 units above the band's middle, but never above 150; and the dim behind the fail card from the top
    /// down to 6 units into the bays band, above the rail, so the full bays that ended the level stay bright.
    /// </summary>
    public readonly struct PlayOverlays
    {
        private const int ToastInset = 14;
        private const int FailCardLift = 120;
        private const int HighestFailCard = 150;
        private const int DimIntoBays = 6;

        private PlayOverlays(PanelRect lotBand, PanelRect baysBand, VerticalPanelUnits screenHeight)
        {
            ToastTop = new VerticalPanelUnits(lotBand.Y.Value + ToastInset);
            FailCardTop = new VerticalPanelUnits(Math.Max(HighestFailCard, lotBand.Y.Value + (lotBand.Size.Height.Value / 2) - FailCardLift));
            DimBottom = new VerticalPanelUnits(Math.Max(0, screenHeight.Value - baysBand.Y.Value - DimIntoBays));
        }

        /// <summary>The top of a toast.</summary>
        public VerticalPanelUnits ToastTop { get; }

        /// <summary>The top of the fail card.</summary>
        public VerticalPanelUnits FailCardTop { get; }

        /// <summary>How far above the screen's bottom the dim ends: the height it leaves clear at the bottom.</summary>
        public VerticalPanelUnits DimBottom { get; }

        /// <summary>The overlays for the bands as laid out on a play screen this high.</summary>
        public static PlayOverlays For(PanelRect lotBand, PanelRect baysBand, VerticalPanelUnits screenHeight) =>
            new PlayOverlays(lotBand, baysBand, screenHeight);
    }
}
