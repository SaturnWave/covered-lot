using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What the phone's piece for Google Play says to the game, as it writes it (GooglePlay.java):
    /// <code>
    /// {"says": "prices", "question": 3, "prices": [{"product": "gold_small", "text": "$1.99", "millionths": 1990000, "currency": "USD", "decimals": 2}]}
    /// {"says": "purchases", "question": 4, "purchases": [{"product": "starter_pack", "id": "a1b2", "state": "acknowledged"}]}
    /// {"says": "silence", "question": 4}
    /// {"says": "news", "purchases": [{"product": "gold_small", "id": "c3d4", "state": "pending"}]}
    /// {"says": "theirs-already"}
    /// {"says": "closed"}
    /// </code>
    /// "decimals" is how many the currency has, and -1 for one the phone does not know. A purchase's "state" is "pending" while
    /// the player has yet to pay, "purchased", or "acknowledged". What the game does not sell, as a product of a later version,
    /// is passed over, and so is a price that is none. Reading is strict otherwise: a text that holds anything else is a fault
    /// of one of the two.
    /// </summary>
    public static class GooglePlayAnswerJson
    {
        private const string SaysMember = "says";
        private const string QuestionMember = "question";
        private const string PricesMember = "prices";
        private const string PurchasesMember = "purchases";
        private const string ProductMember = "product";
        private const string TextMember = "text";
        private const string MillionthsMember = "millionths";
        private const string CurrencyMember = "currency";
        private const string DecimalsMember = "decimals";
        private const string IdMember = "id";
        private const string StateMember = "state";

        /// <summary>More decimals than any currency has, so that a price with a few too many is one that is none, not a fault.</summary>
        private const int MostDecimals = 9;

        /// <summary>The answer the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<GooglePlayAnswer> Read(string text)
        {
            var problems = new List<FileProblem>();
            if (!(JsonReader.Parse(text) is JsonParseResult.Parsed parsed))
            {
                problems.Add(new FileProblem("$", "is not JSON"));
                return new FileLoadResult<GooglePlayAnswer>.Invalid(problems);
            }

            GooglePlayAnswer? answer = null;
            if (JsonFields.Of(parsed.Value, "$", problems) is JsonFields root)
            {
                answer = AnswerOf(root, problems);
                root.RejectUnknownFields();
            }

            return answer != null && problems.Count == 0
                ? new FileLoadResult<GooglePlayAnswer>.Loaded(answer)
                : new FileLoadResult<GooglePlayAnswer>.Invalid(problems);
        }

        private static GooglePlayAnswer? AnswerOf(JsonFields root, List<FileProblem> problems)
        {
            string? says = root.RequiredString(SaysMember);
            switch (says)
            {
                case null:
                    return null;
                case PricesMember:
                    return PricesOf(root, problems);
                case PurchasesMember:
                    int? asked = QuestionOf(root);
                    List<StorePurchase>? there = PurchasesOf(root, problems);
                    return asked != null && there != null ? new GooglePlayAnswer.Purchases(asked.Value, ReadOnlyArray.CopyOf(there)) : null;
                case "silence":
                    return QuestionOf(root) is int unanswered ? new GooglePlayAnswer.Silence(unanswered) : null;
                case "news":
                    return PurchasesOf(root, problems) is List<StorePurchase> purchased ? new GooglePlayAnswer.News(ReadOnlyArray.CopyOf(purchased)) : null;
                case "theirs-already":
                    return new GooglePlayAnswer.TheirsAlready();
                case "closed":
                    return new GooglePlayAnswer.Closed();
                default:
                    root.Report(SaysMember, "is nothing that Google Play says");
                    return null;
            }
        }

        private static int? QuestionOf(JsonFields root) => (int?)root.RequiredInteger(QuestionMember, 1, int.MaxValue);

        private static GooglePlayAnswer.Prices? PricesOf(JsonFields root, List<FileProblem> problems)
        {
            int? question = QuestionOf(root);
            List<Priced>? read = AnswerFields.ObjectsOf(root, PricesMember, problems, PricedOf);
            if (question == null || read == null)
            {
                return null;
            }

            var prices = new Dictionary<StoreProduct, StorePrice>();
            foreach (Priced priced in read)
            {
                if (priced.Product.TryGet(out StoreProduct product) && priced.Price.TryGet(out StorePrice? price))
                {
                    prices[product] = price;
                }
            }

            return new GooglePlayAnswer.Prices(question.Value, prices);
        }

        private static Priced? PricedOf(JsonFields fields)
        {
            string? product = fields.RequiredString(ProductMember);
            string? text = fields.RequiredString(TextMember);
            long? millionths = fields.RequiredInteger(MillionthsMember, 0, long.MaxValue);
            string? currency = fields.RequiredString(CurrencyMember);
            long? decimals = fields.RequiredInteger(DecimalsMember, -1, MostDecimals);
            fields.RejectUnknownFields();
            return product != null && text != null && millionths != null && currency != null && decimals != null
                ? new Priced(StoreProducts.Named(product), StorePrice.FromTheStore(text, millionths.Value, currency, (int)decimals.Value))
                : null;
        }

        private static List<StorePurchase>? PurchasesOf(JsonFields root, List<FileProblem> problems)
        {
            List<Sold>? read = AnswerFields.ObjectsOf(root, PurchasesMember, problems, SoldOf);
            if (read == null)
            {
                return null;
            }

            var purchases = new List<StorePurchase>(read.Count);
            foreach (Sold sold in read)
            {
                if (sold.Purchase.TryGet(out StorePurchase? purchase))
                {
                    purchases.Add(purchase);
                }
            }

            return purchases;
        }

        private static Sold? SoldOf(JsonFields fields)
        {
            string? name = fields.RequiredString(ProductMember);
            string? id = fields.RequiredString(IdMember);
            string? state = fields.RequiredString(StateMember);
            fields.RejectUnknownFields();
            if (id != null && id.Length == 0)
            {
                fields.Report(IdMember, "is empty");
                return null;
            }

            if (name == null || id == null || state == null)
            {
                return null;
            }

            if (!StoreProducts.Named(name).TryGet(out StoreProduct product))
            {
                return new Sold(Option.None<StorePurchase>());
            }

            switch (state)
            {
                case "pending":
                    return SoldAs(PurchaseState.ToBePaid);
                case "purchased":
                    return SoldAs(PurchaseState.Paid);
                case "acknowledged":
                    // What is used up is gone from Google's answers once that is done. Gold that is still there was not used up.
                    return SoldAs(StoreProducts.Lasting.Contains(product) ? PurchaseState.Settled : PurchaseState.Paid);
                default:
                    fields.Report(StateMember, "is no state of a purchase");
                    return null;
            }

            Sold SoldAs(PurchaseState howFar) => new Sold(Option.Some(new StorePurchase(product, new PurchaseId(id), howFar)));
        }

        /// <summary>A product with its price; either is None where the game has no such product, or the price is none.</summary>
        private sealed class Priced
        {
            public Priced(Option<StoreProduct> product, Option<StorePrice> price)
            {
                Product = product;
                Price = price;
            }

            public Option<StoreProduct> Product { get; }

            public Option<StorePrice> Price { get; }
        }

        /// <summary>A purchase; None of a product that the game does not sell.</summary>
        private sealed class Sold
        {
            public Sold(Option<StorePurchase> purchase) => Purchase = purchase;

            public Option<StorePurchase> Purchase { get; }
        }
    }
}
