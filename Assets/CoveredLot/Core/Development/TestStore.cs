using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Shop;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The app store of a development build and of the trial's (U32) until the game has the phone's own (P15 item 6). It asks the
    /// picked design's prices, and in place of a store's own window the game's screens show what it asks (<see cref="Asks"/>),
    /// saying that no money is taken. What it sold it knows until the game ends, and what it sold for good it is told again
    /// then (<see cref="SoldBefore"/>). A release build never makes one.
    /// </summary>
    public sealed class TestStore : IAppStore
    {
        private readonly UtcInstant _openedAt;
        private readonly List<StorePurchase> _sold = new();
        private Action<PurchaseEnd> _ended = _ => { };
        private int _purchases;

        /// <param name="openedAt">The phone's time, which tells this store's purchases from those of an earlier one.</param>
        public TestStore(UtcInstant openedAt) => _openedAt = openedAt;

        /// <summary>What to do when the store begins to ask, or is answered. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        /// <summary>This store never has any: it is paid at once or not at all.</summary>
        public Action HasNews { get; set; } = () => { };

        /// <summary>The product the store asks the player to pay for; None while its window is closed.</summary>
        public Option<StoreProduct> Asks { get; private set; }

        /// <summary>The products that last and were sold before the game was last closed, which only the phone's own book knows.</summary>
        public void SoldBefore(ReadOnlyArray<StoreProduct> products) => _sold.AddRange(products.Select(product => Sale(product, PurchaseState.Settled)));

        public void AskForPrices(Action<Option<StorePrices>> answered) => answered(Option.Some(ShopSamples.Prices));

        public void Buy(StoreProduct product, Action<PurchaseEnd> ended)
        {
            _ended = ended;
            Asks = Option.Some(product);
            Changed();
        }

        public void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered) => answered(Option.Some(ReadOnlyArray.CopyOf(_sold)));

        public void Settle(StorePurchase purchase)
        {
            _sold.RemoveAll(one => one.Id.Equals(purchase.Id));
            if (StoreProducts.Lasting.Contains(purchase.Product))
            {
                _sold.Add(new StorePurchase(purchase.Product, purchase.Id, PurchaseState.Settled));
            }
        }

        /// <summary>The player buys what the store asks about. While its window is closed this changes nothing.</summary>
        public void Sell()
        {
            if (Asks.TryGet(out StoreProduct product))
            {
                StorePurchase sale = Sale(product, PurchaseState.Paid);
                _sold.Add(sale);
                CloseWith(new PurchaseEnd.Bought(sale));
            }
        }

        /// <summary>The player leaves the store's window without the product. While it is closed this changes nothing.</summary>
        public void Leave()
        {
            if (Asks.HasValue)
            {
                CloseWith(new PurchaseEnd.NotBought());
            }
        }

        private void CloseWith(PurchaseEnd end)
        {
            Asks = Option.None<StoreProduct>();
            Changed();
            _ended(end);
        }

        private StorePurchase Sale(StoreProduct product, PurchaseState state)
        {
            _purchases++;
            string name = _openedAt.UnixSeconds.ToString(CultureInfo.InvariantCulture) + "-" + _purchases.ToString(CultureInfo.InvariantCulture);
            return new StorePurchase(product, new PurchaseId(name), state);
        }
    }
}
