namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Whether a window stands upright or lies sideways. It matters on the square form alone, where the inner screen's fold
    /// runs down the middle of an upright window and across the middle of a sideways one, and design B's home keeps its
    /// columns clear of it (docs/design-q173/B/notes.md).
    /// </summary>
    public enum WindowOrientation
    {
        /// <summary>Narrower than high.</summary>
        Upright,

        /// <summary>At least as wide as high, a square window included.</summary>
        Sideways,
    }
}
