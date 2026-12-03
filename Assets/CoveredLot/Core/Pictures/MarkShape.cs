namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The shape each colour wears on its pieces, tokens and swatches in the design (Covered Lot v2: covered-lot-game.js,
    /// COL and markPath), so that no colour is told by its hue alone: red a disc, blue a bar, yellow a ring, green a
    /// diamond, pink a square and orange a plus.
    /// </summary>
    public enum MarkShape
    {
        Disc,
        Bar,
        Ring,
        Diamond,
        Square,
        Plus,
    }
}
