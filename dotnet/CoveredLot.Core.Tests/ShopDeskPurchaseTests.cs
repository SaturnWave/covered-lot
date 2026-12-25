using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
using PuzzleCore;
using PuzzleMeta;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the shop's desk does with the purchases the store has (ShopDesk; P15 item 6, Q110). What the player paid for comes
    /// to the phone once, whenever the store first tells of it, and the store hears each time that they have it. What they pay
    /// for later comes once it is paid. What lasts comes back to a new phone without the gold it brought, and goes once it has
    /// been missing at the store for three days: then the starter pack's skin is gone and the ads are back, and the gold stays.
    /// </summary>
    public sealed class ShopDeskPurchaseTests
    {
        private const long Noon = 1_798_027_200;
        private const long Day = 24 * 60 * 60;

        private readonly ScriptedStore _store = new();
        private readonly MemoryShopBooks _books = new();
        private readonly ShopDesk _desk;

        private long _now = Noon;
        private int _gold;
        private int _changes;

        public ShopDeskPurchaseTests() => _desk = Started();

        [Fact]
        public void A_payment_the_phone_stopped_at_is_handed_out_when_the_player_comes_to_the_game()
        {
            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.LargeGold, "a"));

            _desk.LookAtTheStore();

            Assert.Equal((3600, 999L, 1), (_gold, _desk.Spending.Sum.MinorUnits, _changes));
            Assert.Equal(Option.Some(new UtcInstant(Noon)), _desk.Spending.LastPurchase);
            Assert.Equal(new[] { "a" }, _store.Settled);
        }

        [Fact]
        public void What_is_paid_later_is_the_player_s_once_it_is_paid()
        {
            _store.Ends = _ => new PurchaseEnd.PaidLater();
            PurchaseEnd? end = null;
            _desk.Buy(StoreProduct.SmallGold, how => end = how);
            _store.Purchases = ReadOnlyArray.Of(new StorePurchase(StoreProduct.SmallGold, new PurchaseId("a"), PurchaseState.ToBePaid));
            _desk.LookAtTheStore();
            Assert.IsType<PurchaseEnd.PaidLater>(end);
            Assert.Equal((0, 0L, 0), (_gold, _desk.Spending.Sum.MinorUnits, _changes));
            Assert.Empty(_store.Settled);
            Assert.Empty(_books.Written);

            _now += Day;
            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.SmallGold, "a"));
            _store.HasNews();

            Assert.Equal((600, 199L, 1), (_gold, _desk.Spending.Sum.MinorUnits, _changes));
            Assert.Equal(Option.Some(new UtcInstant(Noon + Day)), _desk.Spending.LastPurchase);
        }

        /// <summary>The store hears of it each time, since it only tells of a payment again when it has not.</summary>
        [Fact]
        public void No_payment_brings_anything_twice_however_often_the_store_tells_of_it()
        {
            _store.Ends = _ => new PurchaseEnd.Bought(ScriptedStore.Paid(StoreProduct.StarterPack, "a"));
            _desk.Buy(StoreProduct.StarterPack, _ => { });
            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.StarterPack, "a"));

            _desk.LookAtTheStore();
            Started().LookAtTheStore();
            Option<int> restored = Option.None<int>();
            _desk.Restore(count => restored = count);

            Assert.Equal((1200, 199L, Option.Some(0)), (_gold, _desk.Spending.Sum.MinorUnits, restored));
            Assert.Equal(new[] { "a", "a", "a", "a" }, _store.Settled);
            Assert.Equal(0, _changes);
        }

        /// <summary>The desk asked before the player bought, and the answer from then comes after.</summary>
        /// <summary>What hears of a purchase may fail; the store has heard by then, which would give the money back otherwise.</summary>
        [Fact]
        public void A_payment_is_told_of_once_and_not_before_the_store_has_heard_that_the_player_has_it()
        {
            var told = new List<string>();
            _desk.Paid = product => told.Add(product + " after " + string.Join(" ", _store.Settled));
            _store.Ends = _ => new PurchaseEnd.Bought(ScriptedStore.Paid(StoreProduct.RemoveAds, "a"));

            _desk.Buy(StoreProduct.RemoveAds, _ => { });
            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.RemoveAds, "a"));
            _desk.LookAtTheStore();

            Assert.Equal(new[] { "RemoveAds after a" }, told);
        }

        [Fact]
        public void An_answer_that_was_overtaken_by_the_purchase_hands_out_nothing_more()
        {
            _store.HoldsAnswers = true;
            _desk.LookAtTheStore();
            _store.HoldsAnswers = false;
            _store.Ends = _ => new PurchaseEnd.Bought(ScriptedStore.Paid(StoreProduct.HugeGold, "a"));
            _desk.Buy(StoreProduct.HugeGold, _ => { });

            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.HugeGold, "a"));
            _store.LetOneAnswerCome();

            Assert.Equal((7800, 1999L), (_gold, _desk.Spending.Sum.MinorUnits));
        }

        [Fact]
        public void A_phone_that_stops_as_it_hands_out_a_payment_never_takes_it_for_nothing()
        {
            _store.Ends = _ => new PurchaseEnd.Bought(ScriptedStore.Paid(StoreProduct.MediumGold, "a"));
            _store.Purchases = ReadOnlyArray.Of(ScriptedStore.Paid(StoreProduct.MediumGold, "a"));
            _books.Writing = () => throw new InvalidOperationException("the phone stops");

            Assert.Throws<InvalidOperationException>(() => _desk.Buy(StoreProduct.MediumGold, _ => { }));
            Assert.Equal(1700, _gold);
            Assert.Empty(_store.Settled);

            _books.Writing = () => { };
            Started().LookAtTheStore();
            Assert.Equal((3400, 499L), (_gold, Started().Spending.Sum.MinorUnits));
            Assert.Equal(new[] { "a" }, _store.Settled);
        }

        [Fact]
        public void Restoring_brings_what_lasts_without_its_gold_and_what_was_never_handed_out_with_it()
        {
            _store.Purchases = ReadOnlyArray.Of(
                new StorePurchase(StoreProduct.RemoveAds, new PurchaseId("a"), PurchaseState.Settled),
                ScriptedStore.Paid(StoreProduct.StarterPack, "b"),
                ScriptedStore.Paid(StoreProduct.SmallGold, "c"),
                new StorePurchase(StoreProduct.HugeGold, new PurchaseId("d"), PurchaseState.ToBePaid));
            Option<int> restored = Option.None<int>();

            _desk.Restore(count => restored = count);

            Assert.Equal((Option.Some(3), 1800), (restored, _gold));
            Assert.Equal(new[] { StoreProduct.StarterPack, StoreProduct.RemoveAds }, _desk.BoughtForGood);
            Assert.Equal(new[] { "b", "c" }, _store.Settled);
        }

        [Theory]
        [InlineData(StoreProduct.StarterPack)]
        [InlineData(StoreProduct.RemoveAds)]
        public void What_lasts_goes_once_the_store_has_lacked_it_for_three_days(StoreProduct product)
        {
            _desk.Buy(product, _ => { });
            int gold = _gold;
            LookAfter(days: 0);
            _changes = 0;

            _now = Noon + (3 * Day) - 1;
            _desk.LookAtTheStore();
            Assert.Equal(new[] { product }, _desk.BoughtForGood);
            Assert.Equal(0, _changes);

            _now = Noon + (3 * Day);
            ShopDesk later = Started();
            later.LookAtTheStore();

            Assert.Empty(later.BoughtForGood);
            Assert.Equal((0L, AdEntitlement.Standard, gold, 1), (later.Spending.Sum.MinorUnits, later.Spending.Ads, _gold, _changes));
            ShopPage page = later.PageOf(new Gold(0), isStarterPackOpen: true, daysSolved: Option.None<int>());
            Assert.Equal((false, false), (page.AdsRemoved, page.HoldOf(LotSkin.Slate).HasValue));
            Assert.NotEqual(StarterPackOffer.None, page.StarterPack);
        }

        [Fact]
        public void An_answer_that_has_the_product_again_starts_its_three_days_anew()
        {
            _desk.Buy(StoreProduct.RemoveAds, _ => { });
            LookAfter(days: 0);
            LookAfter(days: 2, ScriptedStore.BoughtBefore(StoreProduct.RemoveAds).ToArray());
            LookAfter(days: 1);
            LookAfter(days: 2);
            Assert.Equal(new[] { StoreProduct.RemoveAds }, _desk.BoughtForGood);

            LookAfter(days: 1);

            Assert.Empty(_desk.BoughtForGood);
        }

        /// <summary>The store's answer from before the new payment comes after it.</summary>
        [Fact]
        public void A_payment_for_the_product_starts_its_three_days_anew_too()
        {
            _desk.Buy(StoreProduct.RemoveAds, _ => { });
            LookAfter(days: 0);
            _desk.Buy(StoreProduct.RemoveAds, _ => { });

            LookAfter(days: 3);

            Assert.Equal(new[] { StoreProduct.RemoveAds }, _desk.BoughtForGood);
        }

        [Fact]
        public void A_clock_that_was_set_back_counts_the_three_days_from_the_start()
        {
            _desk.Buy(StoreProduct.StarterPack, _ => { });
            LookAfter(days: 1000);
            LookAfter(days: -1000);
            LookAfter(days: 2);
            Assert.Equal(new[] { StoreProduct.StarterPack }, _desk.BoughtForGood);

            LookAfter(days: 1);

            Assert.Empty(_desk.BoughtForGood);
        }

        [Fact]
        public void One_that_is_to_be_paid_again_is_not_there()
        {
            _desk.Buy(StoreProduct.RemoveAds, _ => { });
            var open = new StorePurchase(StoreProduct.RemoveAds, new PurchaseId("later"), PurchaseState.ToBePaid);

            LookAfter(days: 0, open);
            LookAfter(days: 3, open);

            Assert.Empty(_desk.BoughtForGood);
        }

        [Fact]
        public void A_store_that_does_not_answer_takes_nothing_away()
        {
            _desk.Buy(StoreProduct.StarterPack, _ => { });
            _store.IsSilent = true;

            LookAfter(days: 0);
            LookAfter(days: 100);

            Assert.Equal(new[] { StoreProduct.StarterPack }, _desk.BoughtForGood);
        }

        [Theory]
        [InlineData(LotSkin.Slate, LotSkin.Concrete)]
        [InlineData(LotSkin.Brick, LotSkin.Brick)]
        public void Lots_that_had_the_pack_s_skin_have_every_player_s_once_the_pack_is_gone(LotSkin inUse, LotSkin afterwards)
        {
            _desk.Buy(StoreProduct.StarterPack, _ => { });
            _desk.KeepSkin(LotSkin.Brick);
            _desk.Use(inUse);

            LookAfter(days: 0);
            Assert.Equal(inUse, _desk.SkinInUse);
            LookAfter(days: 3);

            Assert.Equal(afterwards, _desk.SkinInUse);
            Assert.Equal(afterwards, Started().SkinInUse);
        }

        /// <summary>What came back from another account's store, or after a refund was undone.</summary>
        [Fact]
        public void What_went_comes_back_without_its_gold_as_the_store_has_it_again()
        {
            _desk.Buy(StoreProduct.StarterPack, _ => { });
            LookAfter(days: 0);
            LookAfter(days: 3);
            _changes = 0;

            LookAfter(days: 1, ScriptedStore.BoughtBefore(StoreProduct.StarterPack).ToArray());

            Assert.Equal(new[] { StoreProduct.StarterPack }, _desk.BoughtForGood);
            Assert.Equal((1200, 199L, 1), (_gold, _desk.Spending.Sum.MinorUnits, _changes));
        }

        [Fact]
        public void A_pack_paid_for_again_before_its_refund_showed_here_counts_once()
        {
            _desk.Buy(StoreProduct.StarterPack, _ => { });
            _desk.Buy(StoreProduct.StarterPack, _ => { });

            Assert.Equal((2400, 199L), (_gold, _desk.Spending.Sum.MinorUnits));
        }

        [Fact]
        public void The_last_twenty_payments_are_noted_and_no_more()
        {
            for (int sale = 1; sale <= 25; sale++)
            {
                _desk.Buy(StoreProduct.SmallGold, _ => { });
            }

            Assert.Equal(Enumerable.Range(6, 20).Select(sale => "sale " + sale), _books.Written[^1].Notes.HandedOut.Select(purchase => purchase.Text));
        }

        private void LookAfter(int days, params StorePurchase[] there)
        {
            _now += days * Day;
            _store.Purchases = ReadOnlyArray.CopyOf(there);
            _desk.LookAtTheStore();
        }

        /// <summary>The desk as the game starts with it, the store's prices in, which are no change to count here.</summary>
        private ShopDesk Started()
        {
            var desk = new ShopDesk(_books, _store, () => new UtcInstant(_now)) { GoldBought = gold => _gold += gold.Value };
            desk.AskForPrices();
            desk.Changed = () => _changes++;

            return desk;
        }
    }
}
