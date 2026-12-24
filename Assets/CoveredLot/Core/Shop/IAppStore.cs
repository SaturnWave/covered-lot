using System;
using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// The phone's app store, as the shop's desk asks it (P15 item 6). Each question is answered once, on the game's thread, and
    /// the answer may take as long as the player needs in the store's own window.
    /// </summary>
    public interface IAppStore
    {
        /// <summary>
        /// What to do when something became of a purchase while nobody was asking, on the game's thread: one that was to be paid
        /// later is paid, or was made on the store's own page. Nothing by default.
        /// </summary>
        Action HasNews { get; set; }

        /// <summary>Asks what everything the shop sells costs this player; None when the store did not answer.</summary>
        void AskForPrices(Action<Option<StorePrices>> answered);

        /// <summary>Lets the player pay for the product in the store's window.</summary>
        void Buy(StoreProduct product, Action<PurchaseEnd> ended);

        /// <summary>
        /// Asks for every purchase of the player's that the store still has: those of the products that last, on whichever phone
        /// they were bought, and any other until it is settled. None when the store did not answer.
        /// </summary>
        void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered);

        /// <summary>
        /// Tells the store that the player has what the purchase brings. Until it has heard that, the store has the purchase in
        /// its answers as paid, so that the game tells it again; after some days it would give the money back.
        /// </summary>
        void Settle(StorePurchase purchase);
    }
}
