namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The two places the design draws a lot (Covered Lot v2, docs/design-v2): the play screen, which leaves 22 units under
    /// the slab for its front face and shadow, and the home screen's attract lot, which leaves 12. Both pad the lot with 8
    /// units of slab on every side.
    /// </summary>
    public enum LotStage
    {
        /// <summary>The play screen's lot band (the prototype's Stage2 with its defaults: pad 8, faceRoom 22).</summary>
        Play,

        /// <summary>The home screen's attract lot (the prototype's home stage: pad 8, faceRoom 12).</summary>
        Home,
    }
}
