namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// The sizes the paper tickets are printed in, one for each kind of window the design the user picked draws them for
    /// (Q199, docs/design-q198/pick/daily.css). Closed set.
    /// </summary>
    public enum TicketForm
    {
        /// <summary>A phone held upright: one tilted ticket, its stubs one under the other.</summary>
        Phone,

        /// <summary>
        /// A phone's window of <see cref="WindowShape.RoomyPhone"/> units or more, as half of an inner screen in a split or a
        /// short phone: the same ticket, a little wider and lower.
        /// </summary>
        Split,

        /// <summary>A tall window, as a tablet held upright: the same ticket, wider still.</summary>
        Tall,

        /// <summary>A square window, as a foldable's inner screen: the ticket lies open across it, two stubs over two.</summary>
        Square,

        /// <summary>A wide window, as a tablet held sideways: three stubs side by side.</summary>
        Wide,
    }
}
