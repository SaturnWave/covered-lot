using PuzzleCore;

namespace CoveredLot.Core.Accounts
{
    /// <summary>Where the phone keeps what it knows of the player's account online, beside the save.</summary>
    public interface IAccountBooks
    {
        /// <summary>The book kept, or None when there is none or it does not read.</summary>
        Option<AccountBook> Read();

        /// <summary>Keeps the book in place of the one before.</summary>
        void Write(AccountBook book);
    }
}
