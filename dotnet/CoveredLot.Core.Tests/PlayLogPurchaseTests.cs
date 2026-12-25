using System.Linq;
using CoveredLot.Core.Data;
using CoveredLot.Core.Shop;
using PuzzleCore.Json;
using SharedClient.Analytics;
using Xunit;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A purchase in the play data (P15 item 7, shared §5): the product by its name at the store, and what it costs in US
    /// dollars, wherever the player bought it. Remove Ads is told by an event of its own as well.
    /// </summary>
    public sealed class PlayLogPurchaseTests
    {
        [Theory]
        [InlineData(StoreProduct.StarterPack, "\"starter_pack\"", "\"USD 199\"")]
        [InlineData(StoreProduct.HugeGold, "\"gold_huge\"", "\"USD 1999\"")]
        public void A_purchase_logs_its_product_and_its_price_in_dollars(StoreProduct product, string name, string price)
        {
            OutboxBatch batch = NewestBatch(Begun().Purchased(product, At(5)));

            Assert.Equal(new[] { "session_start", "iap_purchase" }, Names(batch));
            Assert.Equal(new[] { name, price }, new[] { Field(batch.Events[1], "product"), Field(batch.Events[1], "real_money_price") });
        }

        [Fact]
        public void Remove_Ads_is_told_by_an_event_of_its_own_as_well()
        {
            OutboxBatch batch = NewestBatch(Begun().Purchased(StoreProduct.RemoveAds, At(5)));

            Assert.Equal(new[] { "session_start", "iap_purchase", "remove_ads_purchased" }, Names(batch));
            Assert.All(batch.Events.Skip(1), (JsonObject told) => Assert.Equal("\"USD 499\"", Field(told, "real_money_price")));
        }
    }
}
