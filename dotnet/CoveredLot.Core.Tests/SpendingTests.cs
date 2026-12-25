using System.Linq;
using CoveredLot.Core.Development;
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
    /// What the player has paid for in the store (Spending; K24, Q122, Q125), through the shop's desk: base prices in US
    /// dollars added up, whatever the store asked in the player's own currency, and the ads between levels gone once Remove Ads
    /// is theirs or the sum has reached its price. A price raised later takes that from nobody. What comes back from another
    /// phone counts too, but not as a purchase of today. What was refunded counts no more, and may bring the ads back.
    /// </summary>
    public sealed class SpendingTests
    {
        private const long Noon = 1_798_027_200;

        private readonly ScriptedStore _store = new();

        private long _now = Noon;

        [Fact]
        public void The_base_prices_are_the_design_s()
        {
            StoreProduct[] products = ShopGold.Packs.Append(StoreProduct.StarterPack).Append(StoreProduct.RemoveAds).ToArray();

            Assert.Equal(products.Select(product => ShopSamples.Prices.Of(product).Amount), products.Select(BasePrice.Of));
            Assert.Equal(new Money(new CurrencyCode("USD"), 0), BasePrice.Nothing);
        }

        [Theory]
        [InlineData(0, AdEntitlement.Standard)]
        [InlineData(199, AdEntitlement.Standard, StoreProduct.StarterPack)]
        [InlineData(398, AdEntitlement.Standard, StoreProduct.StarterPack, StoreProduct.SmallGold)]
        [InlineData(499, AdEntitlement.AdsRemovedBySpend, StoreProduct.MediumGold)]
        [InlineData(597, AdEntitlement.AdsRemovedBySpend, StoreProduct.SmallGold, StoreProduct.StarterPack, StoreProduct.SmallGold)]
        [InlineData(2998, AdEntitlement.AdsRemovedBySpend, StoreProduct.HugeGold, StoreProduct.LargeGold)]
        [InlineData(499, AdEntitlement.AdsRemoved, StoreProduct.RemoveAds)]
        [InlineData(698, AdEntitlement.AdsRemoved, StoreProduct.RemoveAds, StoreProduct.SmallGold)]
        public void Purchases_add_up_and_end_the_ads_at_the_price_of_Remove_Ads(int cents, AdEntitlement ads, params StoreProduct[] products)
        {
            ShopDesk desk = DeskOver(new MemoryShopBooks());

            foreach (StoreProduct product in products)
            {
                desk.Buy(product, _ => { });
            }

            Assert.Equal((cents, ads), (desk.Spending.Sum.MinorUnits, desk.Spending.Ads));
            Assert.Equal(ads != AdEntitlement.Standard, desk.PageOf(new Gold(0), isStarterPackOpen: true, daysSolved: Option.None<int>()).AdsRemoved);
        }

        [Fact]
        public void The_last_purchase_has_the_phone_s_time_and_one_that_was_not_made_changes_nothing()
        {
            var books = new MemoryShopBooks();
            ShopDesk desk = DeskOver(books);

            desk.Buy(StoreProduct.SmallGold, _ => { });
            _now += 90;
            _store.Ends = _ => new PurchaseEnd.NotBought();
            desk.Buy(StoreProduct.MediumGold, _ => { });

            Assert.Equal((199L, Option.Some(new UtcInstant(Noon))), (desk.Spending.Sum.MinorUnits, desk.Spending.LastPurchase));
            Assert.Single(books.Written);
        }

        [Fact]
        public void What_comes_back_from_another_phone_counts_but_is_no_purchase_of_today()
        {
            var books = new MemoryShopBooks();
            ShopDesk desk = DeskOver(books);
            _store.Purchases = ScriptedStore.BoughtBefore(StoreProduct.StarterPack, StoreProduct.RemoveAds);

            desk.Restore(_ => { });
            desk.Restore(_ => { });

            foreach (Spending spending in new[] { desk.Spending, DeskOver(books).Spending })
            {
                Assert.Equal((698L, AdEntitlement.AdsRemoved, false), (spending.Sum.MinorUnits, spending.Ads, spending.LastPurchase.HasValue));
            }
        }

        [Fact]
        public void Remove_Ads_itself_still_comes_back_to_a_player_whose_spending_had_ended_the_ads()
        {
            ShopDesk desk = DeskOver(new MemoryShopBooks());
            desk.Buy(StoreProduct.MediumGold, _ => { });
            _store.Purchases = ScriptedStore.BoughtBefore(StoreProduct.RemoveAds);
            Option<int> cameBack = Option.None<int>();

            desk.Restore(count => cameBack = count);

            Assert.Equal((Option.Some(1), AdEntitlement.AdsRemoved), (cameBack, desk.Spending.Ads));
        }

        /// <summary>The book of a player whose spending reached the price Remove Ads had then, $2.99.</summary>
        [Fact]
        public void A_price_raised_later_brings_the_ads_back_to_nobody()
        {
            MemoryShopBooks books = MemoryShopBooks.Keeping(
                "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"adsRemovedBySpend\":true,\"spentCents\":299");
            ShopDesk desk = DeskOver(books);

            desk.Buy(StoreProduct.StarterPack, _ => { });

            Assert.Equal((498L, AdEntitlement.AdsRemovedBySpend), (desk.Spending.Sum.MinorUnits, desk.Spending.Ads));
        }

        /// <summary>The player's phones share their progress (docs/play-games.md): on the others gold for $3.00 was bought.</summary>
        [Fact]
        public void Gold_bought_on_the_player_s_other_phones_counts_toward_the_price_of_Remove_Ads()
        {
            ShopDesk desk = DeskOver(MemoryShopBooks.Keeping(
                "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"spentElsewhereCents\":300"));
            AdEntitlement before = desk.Spending.Ads;

            desk.Buy(StoreProduct.SmallGold, _ => { });

            Assert.Equal((AdEntitlement.Standard, AdEntitlement.AdsRemovedBySpend), (before, desk.Spending.Ads));
            Assert.Equal((199L, 300L), (desk.Spending.Sum.MinorUnits, desk.Spending.Elsewhere.Sum.MinorUnits));
        }

        /// <summary>One of the others had come to the price Remove Ads had then, $2.99. This phone has not, and does not say so of itself.</summary>
        [Fact]
        public void Ads_that_have_ended_on_one_phone_come_on_none_of_the_player_s_others()
        {
            ShopDesk desk = DeskOver(MemoryShopBooks.Keeping(
                "\"skins\":[],\"skinInUse\":\"concrete\",\"starterPack\":\"seen\",\"adsRemoved\":false,\"adsRemovedElsewhere\":true,\"spentElsewhereCents\":299"));

            Assert.Equal((AdEntitlement.AdsRemovedBySpend, AdEntitlement.Standard), (desk.Spending.Ads, desk.Spending.AdsHere));
        }

        [Theory]
        [InlineData(StoreProduct.StarterPack, 199, AdEntitlement.Standard, StoreProduct.StarterPack, StoreProduct.SmallGold)]
        [InlineData(StoreProduct.StarterPack, 398, AdEntitlement.Standard, StoreProduct.StarterPack, StoreProduct.SmallGold, StoreProduct.SmallGold)]
        [InlineData(StoreProduct.StarterPack, 499, AdEntitlement.AdsRemovedBySpend, StoreProduct.StarterPack, StoreProduct.MediumGold)]
        [InlineData(StoreProduct.StarterPack, 499, AdEntitlement.AdsRemoved, StoreProduct.StarterPack, StoreProduct.RemoveAds)]
        [InlineData(StoreProduct.RemoveAds, 398, AdEntitlement.Standard, StoreProduct.RemoveAds, StoreProduct.SmallGold, StoreProduct.SmallGold)]
        [InlineData(StoreProduct.RemoveAds, 499, AdEntitlement.AdsRemovedBySpend, StoreProduct.RemoveAds, StoreProduct.MediumGold)]
        public void What_was_refunded_is_not_spent_and_the_ads_come_back_unless_the_rest_removes_them(
            StoreProduct refunded, int cents, AdEntitlement ads, params StoreProduct[] products)
        {
            ShopDesk desk = DeskOver(new MemoryShopBooks());
            foreach (StoreProduct product in products)
            {
                desk.Buy(product, _ => { });
            }

            _store.Purchases = ScriptedStore.BoughtBefore(products.Where(product => product != refunded).ToArray());
            desk.LookAtTheStore();
            _now += 3 * 24 * 60 * 60;
            desk.LookAtTheStore();

            Assert.Equal((cents, ads), (desk.Spending.Sum.MinorUnits, desk.Spending.Ads));
        }

        private ShopDesk DeskOver(MemoryShopBooks books) => new(books, _store, () => new UtcInstant(_now));
    }
}
