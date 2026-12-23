using System;
using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// The phone's app store, as the shop's desk asks it (P15 item 6). Each call answers once, on the game's thread, and may take
    /// as long as the player needs in the store's own window.
    /// </summary>
    public interface IAppStore
    {
        /// <summary>Asks what everything the shop sells costs this player; None when the store did not answer.</summary>
        void AskForPrices(Action<Option<StorePrices>> answered);

        /// <summary>Lets the player pay for the product in the store's window.</summary>
        void Buy(StoreProduct product, Action<PurchaseEnd> ended);

        /// <summary>Asks which of the products that last the player has bought, on any phone: the starter pack and Remove Ads. None when the store did not answer.</summary>
        void AskForPurchases(Action<Option<ReadOnlyArray<StoreProduct>>> answered);
    }
}
