using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// Google Play as the shop's store (P15 item 6, Q236), over the phone's piece that speaks with it (<see cref="IGooglePlay"/>).
    /// <list type="bullet">
    /// <item><description>Each question gets a number and one answer. A second one, or one to a question of nobody's, is let go of.</description></item>
    /// <item><description>Before its window opens Google is asked for the product's price anew, as it may refuse to sell at one it gave long
    /// ago. The window opens without an answer too: then it says itself what is wrong.</description></item>
    /// <item><description>What the window sold comes with Google's news. Should they stay away, the window's end is told by the next answer
    /// about all purchases: that is asked for when the player is back in the game, so the window is closed.</description></item>
    /// </list>
    /// </summary>
    public sealed class GooglePlayStore : IAppStore
    {
        private readonly IGooglePlay _google;

        /// <summary>What waits for an answer, by its question's number.</summary>
        private readonly Dictionary<int, Action<GooglePlayAnswer>> _waiting = new();

        private int _questions;

        /// <summary>The purchase under way; None while there is none.</summary>
        private Option<Sale> _sale = Option.None<Sale>();

        public GooglePlayStore(IGooglePlay google)
        {
            _google = google;
            _google.Says = Hear;
        }

        public Action HasNews { get; set; } = () => { };

        public void AskForPrices(Action<Option<StorePrices>> answered) =>
            AskForPricesOf(StoreProducts.All, prices => answered(StorePrices.IfComplete(prices)));

        public void Buy(StoreProduct product, Action<PurchaseEnd> ended)
        {
            if (_sale.HasValue)
            {
                throw new InvalidOperationException("The store has one window, and a purchase is under way in it.");
            }

            var sale = new Sale(product, ended);
            _sale = Option.Some(sale);
            AskForPricesOf(ReadOnlyArray.Of(product), _ =>
            {
                sale.HasWindow = true;
                _google.OpenWindow(product);
            });
        }

        public void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered)
        {
            Option<Sale> behind = _sale.TryGet(out Sale? sale) && sale.HasWindow ? _sale : Option.None<Sale>();
            _google.AskForPurchases(NumberFor(answer =>
            {
                Option<ReadOnlyArray<StorePurchase>> all =
                    answer is GooglePlayAnswer.Purchases there ? Option.Some(there.All) : Option.None<ReadOnlyArray<StorePurchase>>();
                if (behind.TryGet(out Sale? open) && IsUnderWay(open))
                {
                    End(open, EndIn(all.Or(ReadOnlyArray.Empty<StorePurchase>()), open.Product).Or(new PurchaseEnd.NotBought()));
                }

                answered(all);
            }));
        }

        public void Settle(StorePurchase purchase)
        {
            if (StoreProducts.Lasting.Contains(purchase.Product))
            {
                _google.Acknowledge(purchase.Id);
            }
            else
            {
                _google.UseUp(purchase.Id);
            }
        }

        /// <summary>What the products cost; those without a price are missing, which are all when Google does not answer.</summary>
        private void AskForPricesOf(ReadOnlyArray<StoreProduct> products, Action<IReadOnlyDictionary<StoreProduct, StorePrice>> answered) =>
            _google.AskForPrices(
                NumberFor(answer => answered(answer is GooglePlayAnswer.Prices prices ? prices.All : new Dictionary<StoreProduct, StorePrice>())),
                products);

        private int NumberFor(Action<GooglePlayAnswer> answered)
        {
            _questions++;
            _waiting.Add(_questions, answered);
            return _questions;
        }

        private void Hear(GooglePlayAnswer answer)
        {
            switch (answer)
            {
                case GooglePlayAnswer.Prices prices:
                    Answer(prices.Question, prices);
                    break;
                case GooglePlayAnswer.Purchases purchases:
                    Answer(purchases.Question, purchases);
                    break;
                case GooglePlayAnswer.Silence silence:
                    Answer(silence.Question, silence);
                    break;
                case GooglePlayAnswer.News news:
                    TakeIn(news.Purchased);
                    break;
                case GooglePlayAnswer.TheirsAlready:
                    EndTheSale(new PurchaseEnd.TheirsAlready());
                    break;
                case GooglePlayAnswer.Closed:
                    EndTheSale(new PurchaseEnd.NotBought());
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(answer), answer, "Google Play says nothing of this kind.");
            }
        }

        private void Answer(int question, GooglePlayAnswer answer)
        {
            if (_waiting.TryGetValue(question, out Action<GooglePlayAnswer>? answered))
            {
                _waiting.Remove(question);
                answered(answer);
            }
        }

        /// <summary>
        /// The news end the purchase under way when they are of its product, or of nothing at all, as when Google has not signed
        /// what the window sold. Any other are of something nobody waits for.
        /// </summary>
        private void TakeIn(ReadOnlyArray<StorePurchase> purchased)
        {
            if (_sale.TryGet(out Sale? sale) && (purchased.Count == 0 || purchased.Any(purchase => purchase.Product == sale.Product)))
            {
                End(sale, EndIn(purchased, sale.Product).Or(new PurchaseEnd.NotBought()));
            }
            else if (purchased.Count > 0)
            {
                HasNews();
            }
        }

        /// <summary>How the window closed on the product, by the purchases there are; None when none is the product's.</summary>
        private static Option<PurchaseEnd> EndIn(ReadOnlyArray<StorePurchase> purchases, StoreProduct product)
        {
            foreach (StorePurchase purchase in purchases)
            {
                if (purchase.Product == product)
                {
                    return Option.Some<PurchaseEnd>(purchase.State switch
                    {
                        PurchaseState.ToBePaid => new PurchaseEnd.PaidLater(),
                        PurchaseState.Paid => new PurchaseEnd.Bought(purchase),
                        PurchaseState.Settled => new PurchaseEnd.TheirsAlready(),
                        _ => throw new ArgumentOutOfRangeException(nameof(purchases), purchase.State, "A purchase is to be paid, paid or settled."),
                    });
                }
            }

            return Option.None<PurchaseEnd>();
        }

        private void EndTheSale(PurchaseEnd end)
        {
            if (_sale.TryGet(out Sale? sale))
            {
                End(sale, end);
            }
        }

        private void End(Sale sale, PurchaseEnd end)
        {
            _sale = Option.None<Sale>();
            sale.Ended(end);
        }

        private bool IsUnderWay(Sale sale) => _sale.TryGet(out Sale? now) && ReferenceEquals(now, sale);

        /// <summary>A purchase under way: its product, who waits for its end, and whether Google was asked to open its window.</summary>
        private sealed class Sale
        {
            public Sale(StoreProduct product, Action<PurchaseEnd> ended)
            {
                Product = product;
                Ended = ended;
            }

            public StoreProduct Product { get; }

            public Action<PurchaseEnd> Ended { get; }

            public bool HasWindow { get; set; }
        }
    }
}
