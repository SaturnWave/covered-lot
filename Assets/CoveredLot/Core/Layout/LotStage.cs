namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The places the design draws a lot: the play screen and the home screen's attract lot (Covered Lot v2, docs/design-v2),
    /// and the page of a duel's replay (Q199). The home's leaves 12 units under the slab for its front face and shadow, the
    /// others 22. All pad the lot with 8 units of slab on every side.
    /// </summary>
    public enum LotStage
    {
        /// <summary>The play screen's lot band (the prototype's Stage2 with its defaults: pad 8, faceRoom 22).</summary>
        Play,

        /// <summary>The home screen's attract lot (the prototype's home stage: pad 8, faceRoom 12).</summary>
        Home,

        /// <summary>
        /// A replay's lot: the play screen's, but nobody solves it, so it shows none of the clues' numbers and links, and it
        /// ends as the try left it.
        /// </summary>
        Replay,
    }
}
