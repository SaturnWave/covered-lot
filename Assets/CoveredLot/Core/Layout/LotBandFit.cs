namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The play screen's lot band as fitted to its column: the height <see cref="LotGeometry.PlayBandHeight"/> works out for
    /// the room the column's other rows leave, and the column it was fitted in. The panel snaps each row's edges to its
    /// pixels, so the other rows' measured heights move by a pixel as the band's own height moves the rows below it, and at a
    /// cell boundary each of two heights can measure room for the other. In a panel of 0.6 pixels a unit, form A's Level 88
    /// (an 8x8 lot with three tag rows) measured room for a band of 326 with a band of 334 in place, and room for 334 with
    /// 326 in place, so the screen gave the band a new height at every update and never loaded the lot. Within one column
    /// the fit therefore only lowers the band once it has given one: the lower band has room under either measure, so the
    /// fit settles there. A column of another size, as the Fold's unfolding makes, starts a fit afresh, as a new level does.
    /// A fresh fit's first measure can be taken before the panel has laid the level's own rows out: opened after Level 76
    /// on a tablet upright, Level 83 kept a cell of 51 where its room gives 54 (Q174's captures). The next measure
    /// therefore replaces the first, taller or lower, and only then does the fit keep to lowering.
    /// </summary>
    public sealed class LotBandFit
    {
        private readonly bool _first;

        private LotBandFit(PanelSize column, VerticalPanelUnits band, bool first)
        {
            Column = column;
            Band = band;
            _first = first;
        }

        /// <summary>The column the band was fitted in: the lot band's width and the column's height.</summary>
        public PanelSize Column { get; }

        /// <summary>The band's height.</summary>
        public VerticalPanelUnits Band { get; }

        /// <summary>A level's first fit: the band asked for, in the column measured, which the next measure replaces either way.</summary>
        public static LotBandFit First(PanelSize column, VerticalPanelUnits asked) => new(column, asked, first: true);

        /// <summary>
        /// The fit after the next measure: in a column of another size a first fit again; in the same column the band asked
        /// for, unless this fit is not a first one and the band asked for is taller than its band, which then stays.
        /// </summary>
        public LotBandFit Next(PanelSize column, VerticalPanelUnits asked) =>
            !HasSize(column) ? First(column, asked)
            : !_first && asked.Value > Band.Value ? this
            : new LotBandFit(column, asked, first: false);

        private bool HasSize(PanelSize column) =>
            column.Width.Value == Column.Width.Value && column.Height.Value == Column.Height.Value;
    }
}
