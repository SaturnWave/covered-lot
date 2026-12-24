namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The line from the covered piece's nose to the first piece in its way, on the small lot of a card for a new kind of tag
    /// (<see cref="NewTagLot"/>): the mark the play screen draws for such a tag (<see cref="AheadLinkPicture"/>), larger.
    /// </summary>
    public sealed class NewTagLink
    {
        internal NewTagLink(int column, bool isSame)
        {
            Column = column;
            IsSame = isSame;
        }

        /// <summary>The column of the cell it ends at, in the covered piece's row, from 0.</summary>
        public int Column { get; }

        /// <summary>Whether its sign says the same colour; it is struck through for another one.</summary>
        public bool IsSame { get; }
    }
}
