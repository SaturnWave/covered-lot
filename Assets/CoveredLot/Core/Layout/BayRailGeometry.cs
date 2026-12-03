using System;
using PuzzleCore;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where the design draws the exit dock's rail and its bays (Covered Lot v2: covered-lot-game-v2.js, Stage2.layout and
    /// drawBays), in whole panel units from the top-left corner of the element the band is measured in: square wells in a
    /// row, 6 units apart, as large as the band's width allows up to 50, with 9 units of rail around them; the rail centred
    /// across the band (half a unit going right, as the prototype's Math.round does) and 14 units below the band's top, to
    /// leave room for the PAR flag. The flag stands in the gap after the par's last well, when the par is less than the
    /// bays.
    /// </summary>
    public sealed class BayRailGeometry
    {
        /// <summary>The space between two neighbouring wells.</summary>
        public const int Gap = 6;

        /// <summary>The rail's rim around the wells.</summary>
        public const int Pad = 9;

        private const int LargestWell = 50;
        private const int FlagRoom = 14;

        private BayRailGeometry(PanelRect rail, int well, int bays)
        {
            Rail = rail;
            Well = well;
            Bays = bays;
        }

        /// <summary>The rail, wells and rim, without its front face and shadow.</summary>
        public PanelRect Rail { get; }

        /// <summary>The side of every well.</summary>
        public int Well { get; }

        /// <summary>How many wells the rail holds: the level's bays.</summary>
        public int Bays { get; }

        /// <summary>
        /// The rail for this many bays in the band, or None when the band is too narrow for wells of one unit, as it can be
        /// before its first layout.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="bays"/> is less than 1.</exception>
        public static Option<BayRailGeometry> Fit(PanelRect band, int bays)
        {
            if (bays < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(bays), "A rail holds one bay or more.");
            }

            int room = band.Size.Width.Value - (2 * Pad) - ((bays - 1) * Gap);
            if (room < bays)
            {
                return Option.None<BayRailGeometry>();
            }

            int well = Math.Min(LargestWell, room / bays);
            int width = (bays * well) + ((bays - 1) * Gap) + (2 * Pad);
            var rail = new PanelRect(
                new HorizontalPanelUnits(band.X.Value + LotGeometry.HalfRoundedUp(band.Size.Width.Value - width)),
                new VerticalPanelUnits(band.Y.Value + FlagRoom),
                new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(well + (2 * Pad))));
            return Option.Some(new BayRailGeometry(rail, well, bays));
        }

        /// <summary>The well of the bay at this place, from 0 at the left.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="place"/> is outside the rail.</exception>
        public PanelRect WellAt(int place)
        {
            if (place < 0 || place >= Bays)
            {
                throw new ArgumentOutOfRangeException(nameof(place), "The rail has no well at this place.");
            }

            return new PanelRect(
                new HorizontalPanelUnits(Rail.X.Value + Pad + (place * (Well + Gap))),
                new VerticalPanelUnits(Rail.Y.Value + Pad),
                new PanelSize(new HorizontalPanelUnits(Well), new VerticalPanelUnits(Well)));
        }

        /// <summary>
        /// Where the PAR flag's pole stands: the middle of the gap after the par's last well. None when the par takes every
        /// bay, as the prototype then draws no flag.
        /// </summary>
        public Option<HorizontalPanelUnits> ParPoleX(int par)
        {
            if (par < 1 || par >= Bays)
            {
                return Option.None<HorizontalPanelUnits>();
            }

            return Option.Some(new HorizontalPanelUnits(Rail.X.Value + Pad + (par * (Well + Gap)) - (Gap / 2)));
        }
    }
}
