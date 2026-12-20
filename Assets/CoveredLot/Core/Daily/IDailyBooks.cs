using PuzzleCore;

namespace CoveredLot.Core.Daily
{
    /// <summary>Where the phone keeps the player's Daily Lot, beside the save.</summary>
    public interface IDailyBooks
    {
        /// <summary>The book kept, or None when there is none or it does not read.</summary>
        Option<DailyBook> Read();

        /// <summary>Keeps the book in place of the one before.</summary>
        void Write(DailyBook book);
    }
}
