using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The phone's store as Google Play behaves, in memory. A purchase is there from its payment, or from the choice to pay
    /// later, until it is used up: gold is once the game has said that the player has it, while what lasts stays, unless it is
    /// refunded. What is there cannot be bought again. Every answer is on its way until the test lets it come, says how things
    /// stood when it was asked, and is lost when the phone stops. Without a connection nothing is sold, told or heard.
    /// </summary>
    internal sealed class MemoryPlayStore : IAppStore
    {
        private readonly List<StorePurchase> _there = new();
        private readonly List<Action> _onTheirWay = new();
        private int _sales;

        public bool IsReachable { get; set; } = true;

        /// <summary>How the player closes the store's window the next time.</summary>
        public Payment Pays { get; set; } = Payment.Now;

        /// <summary>Every product that was paid for, once for each payment.</summary>
        public List<StoreProduct> PaidFor { get; } = new();

        public Action HasNews { get; set; } = () => { };

        public int AnswersOnTheirWay => _onTheirWay.Count;

        /// <summary>The products that last and are the player's here, whoever knows of it.</summary>
        public IEnumerable<StoreProduct> Lasting =>
            StoreProducts.Lasting.Where(product => _there.Any(purchase => purchase.Product == product && purchase.State != PurchaseState.ToBePaid));

        /// <summary>Whether a payment is here that the game has not said to have handed out.</summary>
        public bool HasUnsettled => _there.Any(purchase => purchase.State == PurchaseState.Paid);

        public void AskForPrices(Action<Option<StorePrices>> answered)
        {
            Option<StorePrices> prices = IsReachable ? Option.Some(ShopSamples.Prices) : Option.None<StorePrices>();
            _onTheirWay.Add(() => answered(prices));
        }

        public void Buy(StoreProduct product, Action<PurchaseEnd> ended)
        {
            PurchaseEnd end = EndOf(product);
            _onTheirWay.Add(() => ended(end));
        }

        public void AskForPurchases(Action<Option<ReadOnlyArray<StorePurchase>>> answered)
        {
            Option<ReadOnlyArray<StorePurchase>> all = IsReachable ? Option.Some(ReadOnlyArray.CopyOf(_there)) : Option.None<ReadOnlyArray<StorePurchase>>();
            _onTheirWay.Add(() => answered(all));
        }

        public void Settle(StorePurchase purchase)
        {
            int index = _there.FindIndex(one => one.Id.Equals(purchase.Id));
            if (!IsReachable || index < 0)
            {
                return;
            }

            if (StoreProducts.Lasting.Contains(purchase.Product))
            {
                _there[index] = new StorePurchase(purchase.Product, purchase.Id, PurchaseState.Settled);
            }
            else
            {
                _there.RemoveAt(index);
            }
        }

        /// <summary>One of the answers under way comes, the first asked for unless another overtakes it.</summary>
        public void LetAnswerCome(int index = 0)
        {
            Action answer = _onTheirWay[index];
            _onTheirWay.RemoveAt(index);
            answer();
        }

        /// <summary>The phone stops: what was on its way to the game is lost, and nobody hears any news.</summary>
        public void PhoneStops()
        {
            _onTheirWay.Clear();
            HasNews = () => { };
        }

        /// <summary>The player pays for what was to be paid later. Whether anything was.</summary>
        public bool PayWhatIsOpen()
        {
            int index = _there.FindIndex(purchase => purchase.State == PurchaseState.ToBePaid);
            if (index < 0)
            {
                return false;
            }

            _there[index] = new StorePurchase(_there[index].Product, _there[index].Id, PurchaseState.Paid);
            PaidFor.Add(_there[index].Product);
            TellTheNews();
            return true;
        }

        /// <summary>The player gets their money back for a product that lasts and that the game has handed out. Whether there was one.</summary>
        public bool Refund(StoreProduct lasting) =>
            _there.RemoveAll(purchase => purchase.Product == lasting && purchase.State == PurchaseState.Settled) > 0;

        private PurchaseEnd EndOf(StoreProduct product)
        {
            if (!IsReachable || Pays == Payment.Never)
            {
                return new PurchaseEnd.NotBought();
            }

            if (_there.Any(purchase => purchase.Product == product))
            {
                return new PurchaseEnd.TheirsAlready();
            }

            var purchase = new StorePurchase(product, new PurchaseId("sale " + ++_sales), Pays == Payment.Now ? PurchaseState.Paid : PurchaseState.ToBePaid);
            _there.Add(purchase);
            if (Pays == Payment.Later)
            {
                return new PurchaseEnd.PaidLater();
            }

            PaidFor.Add(product);
            return new PurchaseEnd.Bought(purchase);
        }

        private void TellTheNews()
        {
            if (IsReachable)
            {
                HasNews();
            }
        }

        /// <summary>What a player does in the store's window.</summary>
        internal enum Payment
        {
            Now,

            Later,

            Never,
        }
    }
}
