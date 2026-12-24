using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>An app store in memory, with the design's prices. It answers at once, or, while the test holds its answers, one at a time.</summary>
    internal sealed class ScriptedStore : IAppStore
    {
        private readonly Queue<Action> _held = new();
        private int _sales;

        public ScriptedStore() => Ends = product => new PurchaseEnd.Bought(Paid(product, "sale " + ++_sales));

        /// <summary>What the game asked of it, in order: "prices", "buy SmallGold", "purchases".</summary>
        public List<string> Asked { get; } = new();

        /// <summary>The names of the purchases it was told that the player has, in order.</summary>
        public List<string> Settled { get; } = new();

        public Action HasNews { get; set; } = () => { };

        /// <summary>Whether its answers wait for the test (<see cref="LetOneAnswerCome"/>).</summary>
        public bool HoldsAnswers { get; set; }

        /// <summary>Whether it answers nothing: no prices, and no word on what the player has bought.</summary>
        public bool IsSilent { get; set; }

        /// <summary>How its window closes: the player pays, each time for a purchase of its own.</summary>
        public Func<StoreProduct, PurchaseEnd> Ends { get; set; }

        /// <summary>What it has of the player's.</summary>
        public ReadOnlyArray<StorePurchase> Purchases { get; set; } = ReadOnlyArray.Empty<StorePurchase>();

        /// <summary>What a player has bought for good before, on another phone.</summary>
        public static ReadOnlyArray<StorePurchase> BoughtBefore(params StoreProduct[] products) =>
            ReadOnlyArray.CopyOf(products.Select(product => new StorePurchase(product, new PurchaseId("before " + product), PurchaseState.Settled)).ToList());

        public static StorePurchase Paid(StoreProduct product, string name) => new(product, new PurchaseId(name), PurchaseState.Paid);

        public void AskForPrices(Action<Option<StorePrices>> answered) =>
            Answer("prices", () => answered(IsSilent ? Option.None<StorePrices>() : Option.Some(ShopSamples.Prices)));

        public void Buy(StoreProduct product, Action<PurchaseEnd> ended) => Answer("buy " + product, () => ended(Ends(product)));

        public void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered) =>
            Answer("purchases", () => answered(IsSilent ? Option.None<ReadOnlyArray<StorePurchase>>() : Option.Some(Purchases)));

        public void Settle(StorePurchase purchase) => Settled.Add(purchase.Id.Text);

        public void LetOneAnswerCome() => _held.Dequeue()();

        private void Answer(string asked, Action answer)
        {
            Asked.Add(asked);
            if (HoldsAnswers)
            {
                _held.Enqueue(answer);
            }
            else
            {
                answer();
            }
        }
    }

    /// <summary>The phone's book of the shop in memory, with every book written, in order.</summary>
    internal sealed class MemoryShopBooks : IShopBooks
    {
        private Option<ShopBook> _kept;

        public List<ShopBook> Written { get; } = new();

        /// <summary>What the test does as a book is written: all else the phone keeps is still as it was before.</summary>
        public Action Writing { get; set; } = () => { };

        /// <summary>A phone that keeps the book of these members (<see cref="ShopBookJson"/>), such as <c>"starterPack":"seen"</c> and the rest.</summary>
        public static MemoryShopBooks Keeping(string members)
        {
            string text = "{\"format\":\"covered-lot-shop\",\"formatVersion\":1," + members + "}";
            return new MemoryShopBooks { _kept = Option.Some(Assert.IsType<FileLoadResult<ShopBook>.Loaded>(ShopBookJson.Read(text)).Value) };
        }

        public Option<ShopBook> Read() => _kept;

        public void Write(ShopBook book)
        {
            Writing();
            Written.Add(book);
            _kept = Option.Some(book);
        }
    }
}
