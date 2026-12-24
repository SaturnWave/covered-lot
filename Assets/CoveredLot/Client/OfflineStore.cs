using System;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// An app store that answers every call at once with no answer, as an offline phone's calls end: the release build's until the
    /// game has the phone's own (P15 item 6), and the PlayMode tests' and the development bot's, which never reach a store.
    /// </summary>
    internal sealed class OfflineStore : IAppStore
    {
        /// <summary>It never has any.</summary>
        public Action HasNews { get; set; } = () => { };

        public void AskForPrices(Action<Option<StorePrices>> answered) => answered(Option.None<StorePrices>());

        public void Buy(StoreProduct product, Action<PurchaseEnd> ended) => ended(new PurchaseEnd.NotBought());

        public void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered) => answered(Option.None<ReadOnlyArray<StorePurchase>>());

        public void Settle(StorePurchase purchase)
        {
        }
    }
}
