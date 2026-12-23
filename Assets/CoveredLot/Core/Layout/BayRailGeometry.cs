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
    /// bays. Beside a lot the rail can stand upright, its wells one under another (<see cref="FitUpright"/>).
    /// </summary>
    public sealed class BayRailGeometry
    {
        /// <summary>The space between two neighbouring wells of a lying rail.</summary>
        public const int Gap = 6;

        /// <summary>A lying rail's rim around the wells.</summary>
        public const int Pad = 9;

        private const int LargestWell = 50;
        private const int FlagRoom = 14;

        /// <summary>An upright rail's space between two wells and its rim, which are narrower (the prototype's vertBays).</summary>
        private const int UprightGap = 4;

        private const int UprightPad = 6;

        private BayRailGeometry(PanelRect rail, int well, int bays, bool isUpright)
        {
            Rail = rail;
            Well = well;
            Bays = bays;
            IsUpright = isUpright;
        }

        /// <summary>The rail, wells and rim, without its front face and shadow.</summary>
        public PanelRect Rail { get; }

        /// <summary>The side of every well.</summary>
        public int Well { get; }

        /// <summary>How many wells the rail holds: the level's bays.</summary>
        public int Bays { get; }

        /// <summary>Whether the wells stand one under another, from the top, and not side by side, from the left.</summary>
        public bool IsUpright { get; }

        /// <summary>From one well's edge to the same edge of the next.</summary>
        private int Step => Well + (IsUpright ? UprightGap : Gap);

        private int Rim => IsUpright ? UprightPad : Pad;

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
            return Option.Some(new BayRailGeometry(rail, well, bays, isUpright: false));
        }

        /// <summary>
        /// The rail standing upright in the band, as the prototype stands it beside a lot (its vertBays): the wells one under
        /// another, 4 units apart, as large as the band allows, with 6 units of rail around them, the rail at the band's left
        /// and in the middle of its height. None when the band has no room for wells of one unit.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="bays"/> is less than 1.</exception>
        public static Option<BayRailGeometry> FitUpright(PanelRect band, int bays)
        {
            if (bays < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(bays), "A rail holds one bay or more.");
            }

            int across = band.Size.Width.Value - (2 * UprightPad);
            int down = band.Size.Height.Value - (2 * UprightPad) - ((bays - 1) * UprightGap);
            if (across < 1 || down < bays)
            {
                return Option.None<BayRailGeometry>();
            }

            int well = Math.Min(across, down / bays);
            int height = (bays * well) + ((bays - 1) * UprightGap) + (2 * UprightPad);
            var rail = new PanelRect(
                band.X,
                new VerticalPanelUnits(band.Y.Value + ((band.Size.Height.Value - height) / 2)),
                new PanelSize(new HorizontalPanelUnits(well + (2 * UprightPad)), new VerticalPanelUnits(height)));
            return Option.Some(new BayRailGeometry(rail, well, bays, isUpright: true));
        }

        /// <summary>The well of the bay at this place, from 0 at the left, or at the top of an upright rail.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="place"/> is outside the rail.</exception>
        public PanelRect WellAt(int place)
        {
            if (place < 0 || place >= Bays)
            {
                throw new ArgumentOutOfRangeException(nameof(place), "The rail has no well at this place.");
            }

            return new PanelRect(
                new HorizontalPanelUnits(Rail.X.Value + Rim + (IsUpright ? 0 : place * Step)),
                new VerticalPanelUnits(Rail.Y.Value + Rim + (IsUpright ? place * Step : 0)),
                new PanelSize(new HorizontalPanelUnits(Well), new VerticalPanelUnits(Well)));
        }

        /// <summary>
        /// Where the PAR flag's pole stands: the middle of the gap after the par's last well. None when the par takes every
        /// bay, as the prototype then draws no flag, and on an upright rail, which has a line in its place (<see cref="ParLineY"/>).
        /// </summary>
        public Option<HorizontalPanelUnits> ParPoleX(int par) => !IsUpright && HasAGapAfter(par)
            ? Option.Some(new HorizontalPanelUnits(Rail.X.Value + Pad + (par * Step) - (Gap / 2)))
            : Option.None<HorizontalPanelUnits>();

        /// <summary>
        /// Where the line that marks the par lies across an upright rail: the middle of the gap under the par's last well. None
        /// when the par takes every bay, and on a lying rail.
        /// </summary>
        public Option<VerticalPanelUnits> ParLineY(int par) => IsUpright && HasAGapAfter(par)
            ? Option.Some(new VerticalPanelUnits(Rail.Y.Value + UprightPad + (par * Step) - (UprightGap / 2)))
            : Option.None<VerticalPanelUnits>();

        private bool HasAGapAfter(int par) => par >= 1 && par < Bays;
    }
}
