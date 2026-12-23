using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The app store of a development build until the game has the phone's own (P15 item 6). It asks the picked design's prices,
    /// and in place of a store's own window the game's screens show what it asks (<see cref="Asks"/>), saying that no money is
    /// taken. What it sold it knows until the game ends. A release build never makes one.
    /// </summary>
    public sealed class TestStore : IAppStore
    {
        private readonly List<StoreProduct> _sold = new();
        private Action<PurchaseEnd> _ended = _ => { };

        /// <summary>What to do when the store begins to ask, or is answered. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        /// <summary>The product the store asks the player to pay for; None while its window is closed.</summary>
        public Option<StoreProduct> Asks { get; private set; }

        public void AskForPrices(Action<Option<StorePrices>> answered) => answered(Option.Some(ShopSamples.Prices));

        public void Buy(StoreProduct product, Action<PurchaseEnd> ended)
        {
            _ended = ended;
            Asks = Option.Some(product);
            Changed();
        }

        public void AskForPurchases(Action<Option<ReadOnlyArray<StoreProduct>>> answered) =>
            answered(Option.Some(ReadOnlyArray.CopyOf(_sold.Where(product => product is StoreProduct.StarterPack or StoreProduct.RemoveAds).ToList())));

        /// <summary>The player closes the store's window, with the product or without it. While it is closed this changes nothing.</summary>
        public void Close(PurchaseEnd end)
        {
            if (!Asks.TryGet(out StoreProduct product))
            {
                return;
            }

            Asks = Option.None<StoreProduct>();
            if (end == PurchaseEnd.Bought)
            {
                _sold.Add(product);
            }

            Changed();
            _ended(end);
        }
    }
}
