namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// How the ground of the lot looks (Q107). A skin changes the ground alone: never a piece's colour, its symbol, or how well
    /// it stands out. Closed set, in the order of the shop. The names and their colours are the examples of the design the user
    /// picked (Q199), made as dark as the game's own concrete where they were lighter, until the user decides them.
    /// </summary>
    public enum LotSkin
    {
        /// <summary>The ground of the user's design, which every player has.</summary>
        Concrete,

        /// <summary>The starter pack's own, which gold does not buy.</summary>
        Slate,

        Asphalt,

        Sandstone,

        Brick,

        /// <summary>Stones laid by hand: the Daily Lot's ground for 7 days solved. Like the three after it, it is never sold (Q103, Q222).</summary>
        Cobble,

        /// <summary>A floor of boards, for 30 days solved.</summary>
        Timber,

        /// <summary>Polished dark green marble, for 100 days solved.</summary>
        Marble,

        /// <summary>Black stone inlaid with brass, for 365 days solved.</summary>
        Brass,
    }
}
