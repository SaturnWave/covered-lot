using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Shop;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What gold is worth in money (K24), written as the player's own store writes its prices (StorePrice, StorePrices): the
    /// sign, the point and the mark between the thousands are the price's, and so is the number of decimals it shows. Where a
    /// price is not its amount in plain digits, the currency's code stands before the amount. The worth of a gold price is at
    /// the smallest pack's rate, rounded up. What a phone's store gives counts as prices only when every product has one, in one
    /// currency.
    /// </summary>
    public sealed class StorePriceTests
    {
        [Theory]
        [InlineData("USD", "$1.99", 199, 2, 697, "$6.97")]
        [InlineData("USD", "$1.99", 199, 2, 123_450, "$1234.50")]
        [InlineData("USD", "$1,099.99", 109_999, 2, 123_450, "$1,234.50")]
        [InlineData("EUR", "1,99 EUR", 199, 2, 697, "6,97 EUR")]
        [InlineData("EUR", "0,99 EUR", 99, 2, 5, "0,05 EUR")]
        [InlineData("TRY", "TRY 1.299,00", 129_900, 2, 456_789, "TRY 4.567,89")]
        [InlineData("JPY", "JPY 300", 300, 0, 1_050, "JPY 1050")]
        [InlineData("JPY", "JPY 1,200", 1_200, 0, 14_300, "JPY 14,300")]
        [InlineData("KWD", "KWD 0.610", 610, 3, 2_135, "KWD 2.135")]
        public void Another_amount_is_written_as_the_store_writes_its_price(string currency, string text, long amount, int decimals, long other, string written)
        {
            var price = new StorePrice(text, new Money(new CurrencyCode(currency), amount), decimals);

            Assert.Equal(written, price.Written(new Money(new CurrencyCode(currency), other)));
            Assert.Equal(text, price.Written(price.Amount));
        }

        [Theory]
        [InlineData("IDR", "Rp 29.000", 2_900_000, 2, 10_150_050, "Rp 101.501")]
        [InlineData("CLP", "$2.000", 2_000, 0, 7_000, "$7.000")]
        [InlineData("INR", "Rs 199", 19_900, 2, 69_650, "Rs 697")]
        public void Decimals_the_store_leaves_out_are_left_out_and_the_amount_is_rounded_up(string currency, string text, long amount, int decimals, long other, string written)
        {
            var price = new StorePrice(text, new Money(new CurrencyCode(currency), amount), decimals);

            Assert.Equal(written, price.Written(new Money(new CurrencyCode(currency), other)));
        }

        [Theory]
        [InlineData("a dollar ninety-nine", 199)]
        [InlineData("$1.89 to $1.99", 199)]
        [InlineData("$2.99", 199)]
        [InlineData("$199", 199)]
        public void A_price_that_is_not_its_amount_in_digits_gives_way_to_the_currency_s_code(string text, long amount)
        {
            var price = new StorePrice(text, new Money(new CurrencyCode("USD"), amount), decimals: 2);

            Assert.Equal("USD 6.97", price.Written(new Money(new CurrencyCode("USD"), 697)));
            Assert.Equal("USD 1234.05", price.Written(new Money(new CurrencyCode("USD"), 123_405)));
        }

        [Fact]
        public void A_price_has_some_words_an_amount_and_a_currency_s_decimals_and_writes_only_its_own_currency()
        {
            var dollars = new Money(new CurrencyCode("USD"), 199);

            Assert.Throws<ArgumentException>(() => new StorePrice(" ", dollars, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StorePrice("free", new Money(new CurrencyCode("USD"), 0), 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StorePrice("$1.99", dollars, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new StorePrice("$1.99", dollars, 5));
            Assert.Throws<ArgumentException>(() => new StorePrice("$1.99", dollars, 2).Written(new Money(new CurrencyCode("EUR"), 199)));
        }

        [Theory]
        [InlineData("$1.99", 1_990_000, "USD", 2, 199)]
        [InlineData("JPY 300", 300_000_000, "JPY", 0, 300)]
        [InlineData("KWD 0.610", 610_000, "KWD", 3, 610)]
        [InlineData("$1.99", 1_985_001, "USD", 2, 199)]
        [InlineData("$0.01", 1, "USD", 2, 1)]
        [InlineData("CLF 0.0001", 100, "CLF", 4, 1)]
        public void The_store_s_millionths_become_the_currency_s_smallest_parts_rounded_up(string text, long millionths, string currency, int decimals, long amount)
        {
            Assert.True(StorePrice.FromTheStore(text, millionths, currency, decimals).TryGet(out StorePrice? price));

            Assert.Equal((text, new Money(new CurrencyCode(currency), amount), decimals), (price.Text, price.Amount, price.Decimals));
        }

        [Theory]
        [InlineData("", 1_990_000, "USD", 2)]
        [InlineData(" ", 1_990_000, "USD", 2)]
        [InlineData("free", 0, "USD", 2)]
        [InlineData("$1.99", -1_990_000, "USD", 2)]
        [InlineData("$1.99", 1_990_000, "", 2)]
        [InlineData("$1.99", 1_990_000, "usd", 2)]
        [InlineData("$1.99", 1_990_000, "US$", 2)]
        [InlineData("$1.99", 1_990_000, "USDT", 2)]
        [InlineData("$1.99", 1_990_000, "USD", -1)]
        [InlineData("$1.99", 1_990_000, "USD", 5)]
        public void What_is_no_price_of_a_currency_is_none(string text, long millionths, string currency, int decimals)
        {
            Assert.False(StorePrice.FromTheStore(text, millionths, currency, decimals).HasValue);
        }

        [Fact]
        public void The_store_s_prices_count_only_when_every_product_has_one_in_one_currency()
        {
            Dictionary<StoreProduct, StorePrice> prices = Enum.GetValues<StoreProduct>().ToDictionary(product => product, product => ShopSamples.Prices.Of(product));
            var euros = new Dictionary<StoreProduct, StorePrice>(prices) { [StoreProduct.HugeGold] = new StorePrice("19,99 EUR", new Money(new CurrencyCode("EUR"), 1999), 2) };
            var fewer = new Dictionary<StoreProduct, StorePrice>(prices);
            fewer.Remove(StoreProduct.RemoveAds);

            Assert.True(StorePrices.IfComplete(prices).TryGet(out StorePrices? complete));
            Assert.Equal("$4.99", complete.Of(StoreProduct.RemoveAds).Text);
            Assert.All(new[] { euros, fewer, new Dictionary<StoreProduct, StorePrice>() }, some => Assert.False(StorePrices.IfComplete(some).HasValue));
        }

        [Theory]
        [InlineData(2100, "$6.97")]
        [InlineData(600, "$1.99")]
        [InlineData(150, "$0.50")]
        [InlineData(50, "$0.17")]
        public void Gold_is_worth_what_it_costs_in_the_smallest_pack_rounded_up(int gold, string worth)
        {
            Assert.Equal(worth, ShopSamples.Prices.WorthOf(new Gold(gold)));
        }

        [Fact]
        public void The_store_prices_every_product()
        {
            Dictionary<StoreProduct, StorePrice> prices = Enum.GetValues<StoreProduct>().ToDictionary(product => product, product => ShopSamples.Prices.Of(product));

            Assert.Equal("$19.99", new StorePrices(prices).Of(StoreProduct.HugeGold).Text);
            Assert.All(Enum.GetValues<StoreProduct>(), product =>
                Assert.Throws<ArgumentException>(() => new StorePrices(prices.Where(price => price.Key != product).ToDictionary(price => price.Key, price => price.Value))));
        }
    }
}
