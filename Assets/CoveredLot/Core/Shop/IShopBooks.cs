using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>Where the phone keeps what the player has from the shop, beside the save.</summary>
    public interface IShopBooks
    {
        /// <summary>The book kept, or None when there is none or it does not read.</summary>
        Option<ShopBook> Read();

        /// <summary>Keeps the book in place of the one before.</summary>
        void Write(ShopBook book);
    }
}
