using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Google Play as the shop's store (GooglePlayStore; P15 item 6, Q236): what the game asks of it, in which order, and what
    /// each of its words comes to. Its window opens only once Google was asked for the price anew; how it closed is known from
    /// the news, or, where they stay away, from what is there once the player is back; and news that nobody waits for are the
    /// store's news.
    /// </summary>
    public sealed class GooglePlayStoreTests
    {
        private readonly MemoryGooglePlay _google = new();
        private readonly GooglePlayStore _store;
        private readonly List<PurchaseEnd> _ends = new();
        private int _news;

        public GooglePlayStoreTests() => _store = new GooglePlayStore(_google) { HasNews = () => _news++ };

        [Fact]
        public void The_prices_are_all_the_shop_s_as_Google_gives_them()
        {
            Option<StorePrices> prices = Option.None<StorePrices>();
            _store.AskForPrices(answer => prices = answer);
            _google.LetAnswerCome();

            Assert.True(prices.TryGet(out StorePrices? all));
            Assert.All(StoreProducts.All, product => Assert.Equal((ShopSamples.Prices.Of(product).Text, ShopSamples.Prices.Of(product).Amount), (all.Of(product).Text, all.Of(product).Amount)));
        }

        [Fact]
        public void Without_an_answer_or_without_a_price_for_each_product_there_are_no_prices()
        {
            var answers = new List<bool>();
            _google.IsReachable = false;
            _store.AskForPrices(prices => answers.Add(prices.HasValue));
            _google.LetAnswerCome();
            _store.AskForPrices(prices => answers.Add(prices.HasValue));
            _google.Say("{\"says\":\"prices\",\"question\":2,\"prices\":[{\"product\":\"gold_small\",\"text\":\"$1.99\",\"millionths\":1990000,\"currency\":\"USD\",\"decimals\":2}]}");

            Assert.Equal(new[] { false, false }, answers);
        }

        [Fact]
        public void The_window_opens_once_the_price_was_asked_for_anew_and_what_it_sells_is_bought()
        {
            _store.Buy(StoreProduct.SmallGold, _ends.Add);
            Assert.Equal(new[] { "prices gold_small" }, _google.Calls);

            _google.LetAnswerCome();
            Assert.Equal(new[] { "prices gold_small", "window gold_small" }, _google.Calls);
            Assert.Empty(_ends);

            _google.LetAnswerCome();
            StorePurchase purchase = Assert.IsType<PurchaseEnd.Bought>(Assert.Single(_ends)).Purchase;
            Assert.Equal((StoreProduct.SmallGold, "sale 1", PurchaseState.Paid, 0), (purchase.Product, purchase.Id.Text, purchase.State, _news));
        }

        [Theory]
        [InlineData(MemoryGoogle.Payment.Later, typeof(PurchaseEnd.PaidLater))]
        [InlineData(MemoryGoogle.Payment.Never, typeof(PurchaseEnd.NotBought))]
        internal void What_is_not_paid_in_the_window_is_not_bought(MemoryGoogle.Payment pays, Type end)
        {
            _google.Pays = pays;
            _store.Buy(StoreProduct.HugeGold, _ends.Add);
            LetEveryAnswerCome();

            Assert.Equal(end, Assert.Single(_ends).GetType());
        }

        [Fact]
        public void What_the_player_has_already_is_not_sold_again()
        {
            _store.Buy(StoreProduct.RemoveAds, _ends.Add);
            LetEveryAnswerCome();
            _store.Buy(StoreProduct.RemoveAds, _ends.Add);
            LetEveryAnswerCome();

            Assert.Equal(new[] { typeof(PurchaseEnd.Bought), typeof(PurchaseEnd.TheirsAlready) }, _ends.Select(end => end.GetType()));
        }

        /// <summary>The window then opens at the price that Google gave last, and says itself what is wrong. It cannot open for a product that never had one.</summary>
        [Fact]
        public void The_window_opens_without_an_answer_too_but_not_without_any_price()
        {
            _google.IsReachable = false;
            _store.Buy(StoreProduct.StarterPack, _ends.Add);
            LetEveryAnswerCome();

            Assert.Equal(new[] { "prices starter_pack", "window starter_pack" }, _google.Calls);
            Assert.IsType<PurchaseEnd.NotBought>(Assert.Single(_ends));
        }

        /// <summary>As when the phone takes the window away: the game asks for all purchases when the player is back in it.</summary>
        [Theory]
        [InlineData(MemoryGoogle.Payment.Now, typeof(PurchaseEnd.Bought))]
        [InlineData(MemoryGoogle.Payment.Later, typeof(PurchaseEnd.PaidLater))]
        [InlineData(MemoryGoogle.Payment.Never, typeof(PurchaseEnd.NotBought))]
        internal void A_window_that_closes_without_a_word_is_known_by_what_is_there_once_the_player_is_back(MemoryGoogle.Payment pays, Type end)
        {
            _google.Pays = pays;
            _google.KeepsTheWindowToItself = true;
            int there = -1;
            _store.Buy(StoreProduct.LargeGold, _ends.Add);
            _store.AskForPurchases(_ => { });
            LetEveryAnswerCome();
            Assert.Empty(_ends);

            _store.AskForPurchases(all => there = all.TryGet(out ReadOnlyArray<StorePurchase> purchases) ? purchases.Count : -1);
            LetEveryAnswerCome();

            Assert.Equal(end, Assert.Single(_ends).GetType());
            Assert.Equal(pays == MemoryGoogle.Payment.Never ? 0 : 1, there);
        }

        [Fact]
        public void A_window_that_closes_without_a_word_is_closed_even_when_Google_does_not_answer_any_more()
        {
            _google.KeepsTheWindowToItself = true;
            _store.Buy(StoreProduct.LargeGold, _ends.Add);
            LetEveryAnswerCome();
            _google.IsReachable = false;
            Option<ReadOnlyArray<StorePurchase>> there = Option.Some(ReadOnlyArray.Empty<StorePurchase>());
            _store.AskForPurchases(all => there = all);
            LetEveryAnswerCome();

            Assert.IsType<PurchaseEnd.NotBought>(Assert.Single(_ends));
            Assert.False(there.HasValue);
        }

        /// <summary>The news come late, when the answer about all purchases has ended the purchase already: they bring nothing twice, as the desk notes what it handed out.</summary>
        [Fact]
        public void News_that_come_after_the_purchase_has_ended_are_the_store_s_news()
        {
            _store.Buy(StoreProduct.LargeGold, _ends.Add);
            _google.LetAnswerCome();
            _store.AskForPurchases(_ => { });
            _google.LetAnswerCome(1);
            Assert.IsType<PurchaseEnd.Bought>(Assert.Single(_ends));

            _google.LetAnswerCome();

            Assert.Single(_ends);
            Assert.Equal(1, _news);
        }

        [Fact]
        public void News_of_another_product_leave_the_purchase_under_way_and_those_of_none_end_it()
        {
            _store.Buy(StoreProduct.LargeGold, _ends.Add);
            _google.Say("{\"says\":\"news\",\"purchases\":[{\"product\":\"gold_small\",\"id\":\"a\",\"state\":\"purchased\"}]}");
            Assert.Empty(_ends);
            Assert.Equal(1, _news);

            _google.Say("{\"says\":\"news\",\"purchases\":[]}");
            Assert.IsType<PurchaseEnd.NotBought>(Assert.Single(_ends));
            Assert.Equal(1, _news);
        }

        [Fact]
        public void What_lasts_is_acknowledged_and_gold_is_used_up()
        {
            foreach (StoreProduct product in StoreProducts.All)
            {
                _store.Settle(new StorePurchase(product, new PurchaseId(StoreProducts.NameOf(product)), PurchaseState.Paid));
            }

            Assert.Equal(
                new[] { "acknowledge starter_pack", "use up gold_small", "use up gold_medium", "use up gold_large", "use up gold_huge", "acknowledge remove_ads" },
                _google.Calls);
        }

        [Fact]
        public void A_question_takes_one_answer_and_one_to_no_question_is_let_go_of()
        {
            int answers = 0;
            _store.AskForPurchases(_ => answers++);
            _google.Say("{\"says\":\"silence\",\"question\":1}");
            LetEveryAnswerCome();
            _google.Say("{\"says\":\"silence\",\"question\":7}");
            _google.Say("{\"says\":\"closed\"}");
            _google.Say("{\"says\":\"theirs-already\"}");

            Assert.Equal((1, 0, 0), (answers, _news, _ends.Count));
        }

        [Fact]
        public void One_purchase_at_a_time_is_under_way()
        {
            _store.Buy(StoreProduct.SmallGold, _ends.Add);

            Assert.Throws<InvalidOperationException>(() => _store.Buy(StoreProduct.LargeGold, _ends.Add));
        }

        private void LetEveryAnswerCome()
        {
            while (_google.AnswersOnTheirWay > 0)
            {
                _google.LetAnswerCome();
            }
        }
    }
}
