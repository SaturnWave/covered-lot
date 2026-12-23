using PuzzleCore;

namespace CoveredLot.Core.Lives
{
    /// <summary>Where the phone keeps the player's lives, beside the save.</summary>
    public interface ILivesBooks
    {
        /// <summary>The book kept, or None when there is none or it does not read.</summary>
        Option<LivesBook> Read();

        /// <summary>Keeps the book in place of the one before.</summary>
        void Write(LivesBook book);
    }
}
