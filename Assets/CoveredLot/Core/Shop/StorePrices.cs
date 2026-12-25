using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Shop
{
    /// <summary>What everything the shop sells for money costs this player, as the store answered: every product, in one currency.</summary>
    public sealed class StorePrices
    {
        private readonly IReadOnlyDictionary<StoreProduct, StorePrice> _prices;
        private readonly StorePrice _smallest;

        /// <param name="prices">A price for every product.</param>
        public StorePrices(IReadOnlyDictionary<StoreProduct, StorePrice> prices)
        {
            foreach (StoreProduct product in StoreProducts.All)
            {
                if (!prices.ContainsKey(product))
                {
                    throw new ArgumentException("The store gives a price for " + product + " too.", nameof(prices));
                }
            }

            _prices = prices;
            _smallest = prices[ShopGold.Packs[0]];
        }

        /// <summary>The prices the store gave, if the shop can show them; None where a product has none, or they are not all in one currency.</summary>
        public static Option<StorePrices> IfComplete(IReadOnlyDictionary<StoreProduct, StorePrice> prices)
        {
            bool isComplete = StoreProducts.All.All(prices.ContainsKey)
                && StoreProducts.All.Select(product => prices[product].Amount.Currency).Distinct().Count() == 1;
            return isComplete ? Option.Some(new StorePrices(prices)) : Option.None<StorePrices>();
        }

        public StorePrice Of(StoreProduct product) => _prices[product];

        /// <summary>
        /// What the price in gold is in money, at the smallest pack's rate and rounded up, as the store writes its prices:
        /// "$6.97" for 2,100 gold (K24: every gold price shows it while gold is sold).
        /// </summary>
        public string WorthOf(Gold price) => InMoney(price) is RealMoneyLabel.Shown shown
            ? _smallest.Written(shown.Equivalent)
            : throw new InvalidOperationException("Gold is sold wherever the store gives its prices.");

        /// <summary>The same as an amount: 6.97 USD.</summary>
        public RealMoneyLabel InMoney(Gold price) => RealMoney.For(price, ShopGold.Packs.Select(PackOf).ToList());

        private GoldPack PackOf(StoreProduct product) => new(new ProductId(product.ToString()), ShopGold.In(product), _prices[product].Amount);
    }
}
