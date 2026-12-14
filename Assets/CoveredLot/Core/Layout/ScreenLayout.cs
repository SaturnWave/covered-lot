namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// How the home and play screens are laid out in a window (Q174): design A's column on the narrow windows, and design
    /// B's two columns, the lot beside a panel, on the square and wide ones (docs/design-q173/A and B); since Q180 the home
    /// on those is design C's, its menu beside the attract lot (docs/design-q173/C). The other screens keep the 360-unit
    /// column on every window.
    /// </summary>
    public enum ScreenLayout
    {
        /// <summary>
        /// Design A: one column across the window's width, in today's order, the HUD's stars in the level plate and its
        /// peak and par on the bays line.
        /// </summary>
        Column,

        /// <summary>
        /// Design B on a square window: the top bar across, the lot on the left with its bays under it, and the panel of
        /// the covers and the boosters on the right.
        /// </summary>
        Square,

        /// <summary>
        /// Design B on a wide window: the lot on the left at the window's full height, and on the right the top bar's
        /// plates at the top and the panel of the covers, the boosters and the bays at the foot.
        /// </summary>
        Wide,
    }
}
