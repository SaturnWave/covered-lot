using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Google Play (<see cref="MemoryGoogle"/>) as the phone's piece asks it (<see cref="IGooglePlay"/>): it says everything
    /// in the JSON that the piece writes (GooglePlay.java), which the game's reader reads. Its window can close without a word.
    /// </summary>
    internal sealed class MemoryGooglePlay : MemoryGoogle, IGooglePlay
    {
        private readonly HashSet<StoreProduct> _priced = new();

        public Action<GooglePlayAnswer> Says { get; set; } = _ => { };

        /// <summary>Whether what the player does in the window stays untold, as when the phone takes the window away.</summary>
        public bool KeepsTheWindowToItself { get; set; }

        /// <summary>Every call the game made, in its order: "prices gold_small", "window gold_small", "purchases", "use up sale 1", "acknowledge sale 2".</summary>
        public List<string> Calls { get; } = new();

        public override IAppStore ForAStartedGame() => new GooglePlayStore(this);

        public void AskForPrices(int question, ReadOnlyArray<StoreProduct> products)
        {
            Calls.Add("prices " + string.Join(", ", products.Select(StoreProducts.NameOf)));
            if (IsReachable)
            {
                _priced.UnionWith(products);
            }

            Answer(IsReachable ? "{\"says\":\"prices\",\"question\":" + Text(question) + ",\"prices\":[" + string.Join(",", products.Select(PriceOf)) + "]}" : SilenceTo(question));
        }

        public void AskForPurchases(int question)
        {
            Calls.Add("purchases");
            Answer(IsReachable ? "{\"says\":\"purchases\",\"question\":" + Text(question) + ",\"purchases\":" + ListOf(There) + "}" : SilenceTo(question));
        }

        public void OpenWindow(StoreProduct product)
        {
            Calls.Add("window " + StoreProducts.NameOf(product));
            string end = !_priced.Contains(product) ? "{\"says\":\"closed\"}" : EndOf(product) switch
            {
                PurchaseEnd.TheirsAlready => "{\"says\":\"theirs-already\"}",
                PurchaseEnd.NotBought => "{\"says\":\"closed\"}",
                _ => NewsOf(There[There.Count - 1]),
            };
            if (!KeepsTheWindowToItself)
            {
                Answer(end);
            }
        }

        public void UseUp(PurchaseId purchase)
        {
            Calls.Add("use up " + purchase);
            HearThatItIsUsedUp(purchase);
        }

        public void Acknowledge(PurchaseId purchase)
        {
            Calls.Add("acknowledge " + purchase);
            HearThatItIsTheirs(purchase);
        }

        /// <summary>Google Play says this at once.</summary>
        public void Say(string text) =>
            Says(GooglePlayAnswerJson.Read(text) is FileLoadResult<GooglePlayAnswer>.Loaded loaded
                ? loaded.Value
                : throw new ArgumentException("Google Play's piece says nothing like this.", nameof(text)));

        protected override void NobodyListens() => Says = _ => { };

        /// <summary>Like every word of Google's, the news come after what is on its way already, or overtake it.</summary>
        protected override void Tell(StorePurchase paidLate) => Answer(NewsOf(paidLate));

        private void Answer(string text) => PutOnItsWay(() => Say(text));

        private static string SilenceTo(int question) => "{\"says\":\"silence\",\"question\":" + Text(question) + "}";

        private static string NewsOf(StorePurchase purchase) => "{\"says\":\"news\",\"purchases\":" + ListOf(ReadOnlyArray.Of(purchase)) + "}";

        private static string PriceOf(StoreProduct product)
        {
            StorePrice price = ShopSamples.Prices.Of(product);
            return "{\"product\":\"" + StoreProducts.NameOf(product) + "\",\"text\":\"" + price.Text + "\",\"millionths\":" + Text(price.Amount.MinorUnits * 10_000)
                + ",\"currency\":\"" + price.Amount.Currency.Iso4217 + "\",\"decimals\":" + Text(price.Decimals) + "}";
        }

        private static string ListOf(ReadOnlyArray<StorePurchase> purchases) =>
            "[" + string.Join(",", purchases.Select(purchase => "{\"product\":\"" + StoreProducts.NameOf(purchase.Product) + "\",\"id\":\"" + purchase.Id
                + "\",\"state\":\"" + StateOf(purchase.State) + "\"}")) + "]";

        private static string StateOf(PurchaseState state) => state switch
        {
            PurchaseState.ToBePaid => "pending",
            PurchaseState.Paid => "purchased",
            PurchaseState.Settled => "acknowledged",
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "A purchase is to be paid, paid or settled."),
        };

        private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
