using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleMeta;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The fail card with its rescues (Q234), on the two fails of form A's Level 76 that its drawing shows, whose facts the
    /// engine works out here; and the cards the drawing leaves to its rules: the onboarding's free spare, a rewind that an ad
    /// has brought, one of any length, and the plain card of a fail that nothing can save.
    /// </summary>
    public sealed class FailCardPictureTests
    {
        /// <summary>Level 76 lost where one more bay can still win, and a rewind of up to three moves too.</summary>
        private static readonly byte[] BothCanWin = { 6, 18, 16, 13, 2, 3, 15, 0, 17 };

        /// <summary>Level 76 lost where only a rewind can win, of up to two moves: the move before them lifted a cover.</summary>
        private static readonly byte[] OnlyARewindCanWin = { 16, 18, 5, 2, 0, 6, 3, 10, 17 };

        [Fact]
        public void Where_everything_can_win_the_card_offers_a_bay_a_rewind_and_an_ad_with_their_prices_and_the_player_s_gold()
        {
            FailCardPicture card = CardOf(Lost(BothCanWin, gold: 1230));

            Assert.Equal(("RETRY", "FREE", "LEVELS"), (card.Retry, card.RetryCost, card.WayOut));
            Assert.Equal(Option.Some("One more bay or a rewind can still win."), card.Why);
            Assert.Equal(Option.Some("1,230"), card.Gold);
            Assert.Equal(new[] { "OneMoreBay", "Rewind", "WatchAnAd" }, card.Rescues.Select(rescue => rescue.GetType().Name));
            Assert.All(card.Rescues, rescue => Assert.True(rescue.CanTake));

            var bay = Assert.IsType<RescuePicture.OneMoreBay>(card.Rescues[0]);
            Assert.Equal(("+1", "BAY"), (bay.OneMore, bay.Bay));
            Assert.Equal(("150 GOLD", Option.Some("WORTH $0.50")), PriceOf(bay.Terms));
            Assert.Equal(new[] { Swatch.Pink, Swatch.Yellow, Swatch.Red }, bay.LastParked);

            var rewind = Assert.IsType<RescuePicture.Rewind>(card.Rescues[1]);
            Assert.Equal(("REWIND", "MOVES BACK", Swatch.Pink), (rewind.Word, rewind.MovesBack, rewind.LastIn));
            Assert.Equal(new[] { "1", "2", "3" }, rewind.Lengths.Select(length => length.Label));
            Assert.Equal(new[] { 1, 2, 3 }, rewind.Lengths.Select(length => length.Moves.Value));
            Assert.Equal(("50 GOLD", Option.Some("WORTH $0.17")), PriceOf(rewind.Terms));

            var ad = Assert.IsType<RescuePicture.WatchAnAd>(card.Rescues[2]);
            Assert.Equal(("WATCH", "AN AD", "+1 BAY"), (ad.Watch, ad.AnAd, ad.Brings));
        }

        [Fact]
        public void Where_only_a_rewind_can_win_the_ad_brings_one_and_the_sentence_names_the_longest()
        {
            FailCardPicture card = CardOf(Lost(OnlyARewindCanWin, gold: 230));

            Assert.Equal(new[] { "Rewind", "WatchAnAd" }, card.Rescues.Select(rescue => rescue.GetType().Name));
            Assert.Equal(Option.Some("A rewind of up to 2 moves can still win."), card.Why);
            Assert.Equal(new[] { "1", "2" }, Assert.IsType<RescuePicture.Rewind>(card.Rescues[0]).Lengths.Select(length => length.Label));
            Assert.Equal("REWIND", Assert.IsType<RescuePicture.WatchAnAd>(card.Rescues[1]).Brings);
        }

        [Theory]
        [InlineData(150, true, true)]
        [InlineData(149, false, true)]
        [InlineData(50, false, true)]
        [InlineData(49, false, false)]
        public void What_the_player_s_gold_does_not_reach_stands_there_dull_each_for_itself(int gold, bool takesTheBay, bool takesTheRewind)
        {
            FailCardPicture card = CardOf(Lost(BothCanWin, gold));

            Assert.Equal(new[] { takesTheBay, takesTheRewind, true }, card.Rescues.Select(rescue => rescue.CanTake));
            Assert.Equal(Option.Some(gold.ToString(CultureInfo.InvariantCulture)), card.Gold);
        }

        [Fact]
        public void A_price_shows_no_worth_before_the_store_has_said_what_gold_costs_and_for_a_player_who_cannot_buy()
        {
            var silent = new ScriptedStore { IsSilent = true };
            Navigator unanswered = Lost(BothCanWin, gold: 230, DeskOver(silent, MoneyPurchases.On));
            Navigator without = Lost(BothCanWin, gold: 230, DeskOver(new ScriptedStore(), MoneyPurchases.Off));
            Navigator withoutAShop = Lost(BothCanWin, gold: 230, Desks.None);

            Assert.All(new[] { unanswered, without, withoutAShop }, navigator =>
            {
                var bay = Assert.IsType<RescuePicture.OneMoreBay>(CardOf(navigator).Rescues[0]);
                Assert.Equal(("150 GOLD", Option.None<string>()), PriceOf(bay.Terms));
            });
        }

        [Fact]
        public void A_rewind_an_ad_has_brought_stands_alone_beside_the_retry_and_costs_nothing()
        {
            Navigator navigator = Lost(OnlyARewindCanWin, gold: 0);

            Assert.False(navigator.RewardedAdPlayed());
            FailCardPicture card = CardOf(navigator);

            var rewind = Assert.IsType<RescuePicture.Rewind>(Assert.Single(card.Rescues));
            Assert.Equal("FREE", Assert.IsType<RescueTerms.Free>(rewind.Terms).Words);
            Assert.True(rewind.CanTake);
            Assert.Equal(new[] { "1", "2" }, rewind.Lengths.Select(length => length.Label));
            Assert.Equal(Option.Some("A rewind of up to 2 moves can still win."), card.Why);
            Assert.False(card.Gold.HasValue);
        }

        [Fact]
        public void The_onboarding_s_spare_bay_is_free_and_stands_with_no_gold()
        {
            GameSession session = LostSession(5);
            FailCardPicture card = PictureOf(ChoicesOf(5, new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, limit: 2), session);

            var bay = Assert.IsType<RescuePicture.OneMoreBay>(Assert.Single(card.Rescues));
            Assert.Equal("FREE", Assert.IsType<RescueTerms.Free>(bay.Terms).Words);
            Assert.True(bay.CanTake);
            Assert.Equal(3, bay.LastParked.Count);
            Assert.Equal(Option.Some("One more bay can still win."), card.Why);
            Assert.False(card.Gold.HasValue);
            Assert.Equal("HOME", card.WayOut);
        }

        [Fact]
        public void A_fail_that_nothing_can_save_keeps_the_plain_card()
        {
            GameSession session = LostSession(40);
            FailCardPicture hopeless = PictureOf(ChoicesOf(40, new NearMiss.No(), RewindReach.NotWinnable, limit: 4), session);
            FailCardPicture early = PictureOf(ChoicesOf(4, new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, limit: 4), session);

            Assert.All(new[] { hopeless, early }, card =>
            {
                Assert.Empty(card.Rescues);
                Assert.False(card.Why.HasValue);
                Assert.False(card.Gold.HasValue);
                Assert.Equal("HOME", card.WayOut);
            });
        }

        [Fact]
        public void One_more_bay_alone_says_so_for_gold_too()
        {
            FailCardPicture card = PictureOf(ChoicesOf(40, new NearMiss.Yes(new MoveCount(3)), RewindReach.NotWinnable, limit: 4), LostSession(40));

            Assert.Equal(new[] { "OneMoreBay", "WatchAnAd" }, card.Rescues.Select(rescue => rescue.GetType().Name));
            Assert.Equal(Option.Some("One more bay can still win."), card.Why);
        }

        [Theory]
        [InlineData(1, "1", "A rewind of 1 move can still win.")]
        [InlineData(2, "1 2", "A rewind of up to 2 moves can still win.")]
        [InlineData(3, "1 2 3", "A rewind of up to 3 moves can still win.")]
        [InlineData(4, "1 2 4", "A rewind of up to 4 moves can still win.")]
        [InlineData(5, "1 3 5", "A rewind of up to 5 moves can still win.")]
        public void The_card_offers_three_lengths_at_most_and_the_longest_always(int limit, string lengths, string why)
        {
            FailCardPicture card = PictureOf(ChoicesOf(40, new NearMiss.No(), RewindReach.Winnable, limit), LostSession(40));

            Assert.Equal(lengths, string.Join(" ", Assert.IsType<RescuePicture.Rewind>(card.Rescues[0]).Lengths.Select(length => length.Label)));
            Assert.Equal(Option.Some(why), card.Why);
        }

        [Fact]
        public void Every_word_of_the_card_keeps_the_rules_for_the_game_s_words()
        {
            Navigator earned = Lost(OnlyARewindCanWin, gold: 0);
            _ = earned.RewardedAdPlayed();
            IEnumerable<string> strings = PictureStrings.Of(CardOf(Lost(BothCanWin, gold: 230)), CardOf(Lost(OnlyARewindCanWin, gold: 40)), CardOf(earned));

            Assert.Empty(strings.Distinct().SelectMany(text => CopyRules.BrokenBy(text).Select(rule => "'" + text + "' " + rule)));
        }

        private static Navigator Lost(byte[] moves, int gold) => Lost(moves, gold, DeskOver(new ScriptedStore(), MoneyPurchases.On));

        /// <summary>The owner with this gold on Level 76, lost by these moves, its card shown.</summary>
        private static Navigator Lost(byte[] moves, int gold, Desks desks)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithGold(new Gold(gold)).WithFirstGameOver();
            var navigator = new Navigator(
                new MemorySaves(save), new RecordingCatalogues().Load, OwnerCode.Shipped, StoppedClock.Instance, NoAttemptLog.Instance, NoOfferBook.Instance,
                AnalystOnTheSpot.Instance, desks);
            navigator.ComesToTheFront();
            navigator.ShowLevelList();
            navigator.Open(76);

            Assert.Empty(SessionTaps.TapAll(Assert.IsType<AppScreen.Playing>(navigator.Screen).Session, moves));
            navigator.FailCardShown();
            return navigator;
        }

        private static Desks DeskOver(ScriptedStore store, MoneyPurchases purchases) =>
            Desks.None.With(new ShopDesk(new MemoryShopBooks(), store, purchases, () => new UtcInstant(1_798_000_000)));

        private static FailCardPicture CardOf(Navigator navigator) =>
            FailCardPicture.Of(navigator).TryGet(out FailCardPicture? card) ? card : throw new XunitException("no fail shows its card");

        private static FailCardPicture PictureOf(FailChoices choices, GameSession session) =>
            FailCardPicture.Of(choices, session, new Gold(230), _ => Option.None<string>(), leavesHome: true);

        private static FailChoices ChoicesOf(int level, NearMiss nearMiss, RewindReach reach, int limit) =>
            FailChoices.For(
                Option.Some(new LevelNumber(level)), new OfferFacts(nearMiss, reach, new MoveCount(limit)), freeSparesHad: 0, spareUsed: false, new OfferCount(0),
                new RewardedAdCapState(FirstGame.Completed, new AdCount(0), new AdCount(0), new AdCount(0)), RewardedAds.Simulated);

        private static GameSession LostSession(int level)
        {
            var session = new GameSession(ShippedCatalogue.Entries(TestForm.A)[level]);
            LotPlays.Lose(session);
            return session;
        }

        private static (string Price, Option<string> Worth) PriceOf(RescueTerms terms)
        {
            var forGold = Assert.IsType<RescueTerms.ForGold>(terms);
            return (forGold.Price, forGold.Worth);
        }
    }
}
