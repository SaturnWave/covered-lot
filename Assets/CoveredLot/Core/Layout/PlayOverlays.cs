using System;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where the play screen's overlays stand (Covered Lot v2: the prototype's startLevel), in whole panel units from the
    /// play screen's top-left corner, from the lot band and the bays band as laid out: a toast 14 units into the lot band;
    /// the fail card 120 units above the band's middle, but never above 150; and the opening the dim behind the fail card
    /// leaves lit, from 6 units into the bays band, above the rail, so the full bays that ended the level stay bright. In
    /// design A's column that is the screen's foot from there down, as the prototype's dim covers its screen from the top
    /// down to there; in design B's layouts (Q174) it is the bays band alone, since the lot or the side panel stands
    /// beside the bays there and stays dimmed.
    /// </summary>
    public readonly struct PlayOverlays
    {
        private const int ToastInset = 14;
        private const int FailCardLift = 120;
        private const int HighestFailCard = 150;
        private const int DimIntoBays = 6;

        private PlayOverlays(ScreenLayout layout, PanelRect lotBand, PanelRect baysBand, PanelSize screen)
        {
            ToastTop = new VerticalPanelUnits(lotBand.Y.Value + ToastInset);
            FailCardTop = new VerticalPanelUnits(Math.Max(HighestFailCard, lotBand.Y.Value + (lotBand.Size.Height.Value / 2) - FailCardLift));
            int litTop = Math.Min(screen.Height.Value, baysBand.Y.Value + DimIntoBays);
            Lit = layout switch
            {
                ScreenLayout.Column => new PanelRect(
                    new HorizontalPanelUnits(0),
                    new VerticalPanelUnits(litTop),
                    new PanelSize(screen.Width, new VerticalPanelUnits(screen.Height.Value - litTop))),
                ScreenLayout.Square or ScreenLayout.Wide => new PanelRect(
                    baysBand.X,
                    new VerticalPanelUnits(litTop),
                    new PanelSize(baysBand.Size.Width, new VerticalPanelUnits(Math.Max(0, baysBand.Y.Value + baysBand.Size.Height.Value - litTop)))),
                _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "The play screen has three layouts."),
            };
        }

        /// <summary>The top of a toast.</summary>
        public VerticalPanelUnits ToastTop { get; }

        /// <summary>The top of the fail card.</summary>
        public VerticalPanelUnits FailCardTop { get; }

        /// <summary>The opening the dim leaves lit, from the play screen's top-left corner.</summary>
        public PanelRect Lit { get; }

        /// <summary>The overlays for the bands as laid out on a play screen of this layout and size.</summary>
        public static PlayOverlays For(ScreenLayout layout, PanelRect lotBand, PanelRect baysBand, PanelSize screen) =>
            new PlayOverlays(layout, lotBand, baysBand, screen);
    }
}
