namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The sizes the fail card with its rescues is drawn in, one for each of the design's six windows
    /// (docs/design-q198/pick/fail.html). With a single rescue the card is the phone's on every open window. Closed set.
    /// </summary>
    public enum FailCardForm
    {
        Phone,
        Split,

        /// <summary>A small tablet held upright.</summary>
        Tall,

        /// <summary>A square window held upright, as the open inner screen, whose fold runs down between two choices.</summary>
        Upright,

        /// <summary>A square window held sideways, whose fold runs across between the words and the choices.</summary>
        Sideways,

        Wide,
    }
}
