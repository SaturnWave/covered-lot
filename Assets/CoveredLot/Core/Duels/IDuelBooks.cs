using PuzzleCore;

namespace CoveredLot.Core.Duels
{
    /// <summary>Where the phone keeps the player's duels, beside the save.</summary>
    public interface IDuelBooks
    {
        /// <summary>The book kept, or None when there is none or it does not read.</summary>
        Option<DuelBook> Read();

        /// <summary>Keeps the book in place of the one before.</summary>
        void Write(DuelBook book);
    }
}
