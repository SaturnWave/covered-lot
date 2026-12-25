using PuzzleCore;

namespace CoveredLot.Core.Progress
{
    /// <summary>Where the phone keeps the book of its link with the copy of the player's progress (<see cref="LinkBook"/>).</summary>
    public interface ILinkBooks
    {
        /// <summary>The book kept; None while there is none, or when it does not read.</summary>
        Option<LinkBook> Read();

        /// <summary>Keeps the book in place of the one before.</summary>
        void Write(LinkBook book);
    }
}
