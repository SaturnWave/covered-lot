using System.Linq;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>What the phone's piece for Google Play writes (GooglePlay.java), as the game reads it (GooglePlayAnswerJson).</summary>
    public sealed class GooglePlayAnswerJsonTests
    {
        [Fact]
        public void Prices_are_read_with_the_store_s_words_and_what_is_none_of_the_game_s_or_no_price_is_passed_over()
        {
            var prices = Assert.IsType<GooglePlayAnswer.Prices>(Read(
                "{\"says\":\"prices\",\"question\":3,\"prices\":["
                + "{\"product\":\"gold_small\",\"text\":\"1,99\\u00a0\\u20ac\",\"millionths\":1990000,\"currency\":\"EUR\",\"decimals\":2},"
                + "{\"product\":\"gold_medium\",\"text\":\"\u00a5800\",\"millionths\":800000000,\"currency\":\"JPY\",\"decimals\":0},"
                + "{\"product\":\"gold_large\",\"text\":\"?\",\"millionths\":1990000,\"currency\":\"XXX\",\"decimals\":-1},"
                + "{\"product\":\"season_pass\",\"text\":\"$1\",\"millionths\":1000000,\"currency\":\"USD\",\"decimals\":2}]}"));

            Assert.Equal(3, prices.Question);
            Assert.Equal(new[] { StoreProduct.SmallGold, StoreProduct.MediumGold }, prices.All.Keys.Order());
            Assert.Equal(("1,99\u00a0\u20ac", new Money(new CurrencyCode("EUR"), 199), 2), Parts(prices.All[StoreProduct.SmallGold]));
            Assert.Equal(("\u00a5800", new Money(new CurrencyCode("JPY"), 800), 0), Parts(prices.All[StoreProduct.MediumGold]));
        }

        [Fact]
        public void Purchases_are_read_as_far_as_they_have_come_and_gold_that_is_still_there_was_not_used_up()
        {
            var purchases = Assert.IsType<GooglePlayAnswer.Purchases>(Read(
                "{\"says\":\"purchases\",\"question\":4,\"purchases\":["
                + "{\"product\":\"starter_pack\",\"id\":\"a\",\"state\":\"acknowledged\"},"
                + "{\"product\":\"remove_ads\",\"id\":\"b\",\"state\":\"purchased\"},"
                + "{\"product\":\"gold_small\",\"id\":\"c\",\"state\":\"acknowledged\"},"
                + "{\"product\":\"gold_huge\",\"id\":\"d\",\"state\":\"pending\"},"
                + "{\"product\":\"season_pass\",\"id\":\"e\",\"state\":\"purchased\"}]}"));

            Assert.Equal(4, purchases.Question);
            Assert.Equal(
                new[]
                {
                    (StoreProduct.StarterPack, "a", PurchaseState.Settled), (StoreProduct.RemoveAds, "b", PurchaseState.Paid),
                    (StoreProduct.SmallGold, "c", PurchaseState.Paid), (StoreProduct.HugeGold, "d", PurchaseState.ToBePaid),
                },
                purchases.All.Select(purchase => (purchase.Product, purchase.Id.Text, purchase.State)));
        }

        [Fact]
        public void The_words_that_answer_no_question_are_read_too()
        {
            Assert.Equal("a", Assert.Single(Assert.IsType<GooglePlayAnswer.News>(
                Read("{\"says\":\"news\",\"purchases\":[{\"product\":\"gold_small\",\"id\":\"a\",\"state\":\"purchased\"}]}")).Purchased).Id.Text);
            Assert.Empty(Assert.IsType<GooglePlayAnswer.News>(Read("{\"says\":\"news\",\"purchases\":[]}")).Purchased);
            Assert.Equal(9, Assert.IsType<GooglePlayAnswer.Silence>(Read("{\"says\":\"silence\",\"question\":9}")).Question);
            Assert.IsType<GooglePlayAnswer.TheirsAlready>(Read("{\"says\":\"theirs-already\"}"));
            Assert.IsType<GooglePlayAnswer.Closed>(Read("{\"says\":\"closed\"}"));
        }

        [Theory]
        [InlineData("", "$")]
        [InlineData("[]", "$")]
        [InlineData("{}", "$.says")]
        [InlineData("{\"says\":\"hello\"}", "$.says")]
        [InlineData("{\"says\":\"closed\",\"question\":1}", "$.question")]
        [InlineData("{\"says\":\"silence\"}", "$.question")]
        [InlineData("{\"says\":\"silence\",\"question\":0}", "$.question")]
        [InlineData("{\"says\":\"purchases\",\"question\":1}", "$.purchases")]
        [InlineData("{\"says\":\"news\",\"purchases\":[{\"product\":\"gold_small\",\"id\":\"\",\"state\":\"purchased\"}]}", "$.purchases[0].id")]
        [InlineData("{\"says\":\"news\",\"purchases\":[{\"product\":\"gold_small\",\"id\":\"a\",\"state\":\"sold\"}]}", "$.purchases[0].state")]
        [InlineData("{\"says\":\"news\",\"purchases\":[{\"product\":\"gold_small\",\"id\":\"a\"}]}", "$.purchases[0].state")]
        [InlineData("{\"says\":\"prices\",\"question\":1,\"prices\":[{\"product\":\"gold_small\",\"text\":\"$1.99\",\"millionths\":1990000,\"currency\":\"USD\"}]}", "$.prices[0].decimals")]
        public void Anything_else_is_a_fault_with_its_place(string text, string path)
        {
            var invalid = Assert.IsType<FileLoadResult<GooglePlayAnswer>.Invalid>(GooglePlayAnswerJson.Read(text));
            Assert.Equal(path, Assert.Single(invalid.Problems).Path);
        }

        private static (string Text, Money Amount, int Decimals) Parts(StorePrice price) => (price.Text, price.Amount, price.Decimals);

        private static GooglePlayAnswer Read(string text) => Assert.IsType<FileLoadResult<GooglePlayAnswer>.Loaded>(GooglePlayAnswerJson.Read(text)).Value;
    }
}
