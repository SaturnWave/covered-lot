using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient.Analytics;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The fail offer through the navigator (P12 item 5): a fail shows its choices once its facts are in, the onboarding's
    /// before Level 12 and the fail screen's from it, and only the free retry when the analysis broke, when the player has
    /// had both free spares or when the game session has shown its four screens. The screen counts, the free spare is had
    /// and the log hears the fail's facts once the card shows, and never for a fail left before. A paid option is taken,
    /// once the card shows, for test gold the player has or for a rewarded ad; the save keeps the gold and the free
    /// spares, and the attempt goes on with no end told, to another fail with a screen of its own. Retrying or leaving
    /// declines every option and ends the attempt as the fail, once; even a fail nothing can let go on waits for that
    /// choice, as giving the level up ends it as a concede (NavigatorConcedeTests). A retry starts afresh (P12 item 6):
    /// the spare's bay stays with the attempt it was bought for, and the gold stays spent. Facts that come in after the
    /// level was left change nothing. A win pays its gold and ends the first game; the Example pays nothing and shows
    /// nothing.
    /// </summary>
    public sealed class NavigatorFailOfferTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly OfferFacts NearMissAndRewind = new(new NearMiss.Yes(new MoveCount(3)), RewindReach.Winnable, new MoveCount(2));

        private static readonly OfferFacts OnlyARewind = new(new NearMiss.No(), RewindReach.Winnable, new MoveCount(2));

        [Fact]
        public void A_fail_from_Level_12_waits_for_its_facts_and_its_card_counts_its_screen_once()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, analyst);
            int decided = 0;
            fixture.Navigator.FailDecided = () => decided++;

            Lose(fixture.Playing);
            bool shownBefore = fixture.Navigator.FailShown.HasValue;
            analyst.Finish(NearMissAndRewind);
            int toldBeforeTheCard = fixture.Book.Told.Count + fixture.Log.Told.Count(line => line.StartsWith("fail shown", StringComparison.Ordinal));
            fixture.Navigator.FailCardShown();
            fixture.Navigator.FailCardShown();

            Assert.False(shownBefore);
            Assert.Equal(1, decided);
            var screen = Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator));
            Assert.Equal(new[] { PaidOption.SpareForGold, PaidOption.RewindForGold, PaidOption.AdForSpare }, screen.Paid);
            Assert.Equal(0, toldBeforeTheCard);
            Assert.Equal(new[] { "shown 3 at 0" }, fixture.Book.Told);
            Assert.Equal(1, fixture.Book.FailScreensThisSession.Value);
            Assert.Equal(new[] { "fail shown " + RecordingAttemptLog.Id(fixture.Playing.Session) + " up to 2" }, fixture.Log.Told.Where(line => line.StartsWith("fail shown", StringComparison.Ordinal)));
            Assert.DoesNotContain(fixture.Log.Told, line => line.StartsWith("end", StringComparison.Ordinal));
        }

        [Fact]
        public void No_option_is_taken_before_the_card_shows()
        {
            Fixture screenFixture = OwnerAt(FirstPlainFrom(12), new Gold(200), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Fixture spareFixture = OwnerAt(5, new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(screenFixture.Playing);
            Lose(spareFixture.Playing);

            bool paidBeforeTheCard = screenFixture.Navigator.TakeSpare();
            bool freeBeforeTheCard = spareFixture.Navigator.TakeSpare();
            screenFixture.Navigator.FailCardShown();
            spareFixture.Navigator.FailCardShown();

            Assert.False(paidBeforeTheCard);
            Assert.False(freeBeforeTheCard);
            Assert.True(screenFixture.Navigator.TakeSpare());
            Assert.True(spareFixture.Navigator.TakeSpare());
        }

        [Fact]
        public void A_fail_left_before_its_card_showed_counts_for_nothing()
        {
            Fixture screenFixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Fixture spareFixture = OwnerAt(5, new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(screenFixture.Playing);
            Lose(spareFixture.Playing);
            GameSession failed = screenFixture.Playing.Session;

            screenFixture.Navigator.BackToList();
            spareFixture.Navigator.BackToList();

            Assert.Empty(screenFixture.Book.Told);
            Assert.Equal(0, screenFixture.Book.FailScreensThisSession.Value);
            Assert.DoesNotContain(screenFixture.Log.Told, line => line.StartsWith("fail shown", StringComparison.Ordinal));
            Assert.Equal(1, screenFixture.Log.Told.Count(line => line == "end " + RecordingAttemptLog.Id(failed) + " slots_full"));
            Assert.DoesNotContain(spareFixture.Saves.Written, save => save.FreeSpares > 0);
        }

        [Fact]
        public void Taking_the_spare_for_gold_spends_its_price_keeps_the_save_and_the_attempt_goes_on()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            bool taken = fixture.Navigator.TakeSpare();

            Assert.True(taken);
            Assert.Equal(new Gold(50), fixture.Navigator.Gold);
            Assert.Equal(new Gold(50), fixture.Saves.Written[^1].Gold);
            Assert.Equal(new Outcome.InPlay(), fixture.Playing.Session.Outcome);
            Assert.True(fixture.Playing.Session.SpareUsed);
            Assert.False(fixture.Navigator.FailShown.HasValue);
            Assert.Equal(new[] { "shown 3 at 200", "gold Spare 150 to 50", "answered SpareForGold at 200" }, fixture.Book.Told);
            Assert.DoesNotContain(fixture.Log.Told, line => line.StartsWith("end", StringComparison.Ordinal));
        }

        [Fact]
        public void Gold_short_of_the_price_takes_nothing()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(100), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            bool affords = fixture.Navigator.CanAfford(PaidOption.SpareForGold);
            bool taken = fixture.Navigator.TakeSpare();

            Assert.False(affords);
            Assert.True(fixture.Navigator.CanAfford(PaidOption.RewindForGold));
            Assert.False(taken);
            Assert.IsType<Outcome.Failed>(fixture.Playing.Session.Outcome);
            Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator));
            Assert.Equal(new Gold(100), fixture.Navigator.Gold);
        }

        [Fact]
        public void A_rewind_for_gold_goes_back_the_moves_chosen_within_the_screen_s_limit()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(60), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            int movesAtTheFail = fixture.Playing.Session.MovesMade.Value;

            bool beyondTheLimit = fixture.Navigator.TakeRewind(new MoveCount(3));
            bool taken = fixture.Navigator.TakeRewind(new MoveCount(2));

            Assert.False(beyondTheLimit);
            Assert.True(taken);
            Assert.Equal(movesAtTheFail - 2, fixture.Playing.Session.MovesMade.Value);
            Assert.Equal(new Gold(10), fixture.Navigator.Gold);
            Assert.Equal(new[] { "shown 3 at 60", "gold Rewind 50 to 10", "answered RewindForGold 2 at 60" }, fixture.Book.Told);
        }

        [Fact]
        public void The_ad_grants_the_spare_and_counts_toward_the_attempt_s_ads()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            bool taken = fixture.Navigator.WatchTheAdToItsReward();

            Assert.True(taken);
            Assert.Equal(new Gold(0), fixture.Navigator.Gold);
            Assert.True(fixture.Playing.Session.SpareUsed);
            Assert.Equal(new[] { "shown 3 at 0", "ad Spare Completed 1", "answered AdForSpare at 0" }, fixture.Book.Told);
        }

        [Fact]
        public void A_rewind_an_ad_brings_waits_on_the_card_for_its_length_and_costs_no_gold()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(60), FirstGame.Completed, new FixedAnalyst(OnlyARewind));
            Lose(fixture.Playing);
            bool beforeTheCard = fixture.Navigator.WatchTheAdToItsReward();
            fixture.Navigator.FailCardShown();
            FailChoices offered = Shown(fixture.Navigator);
            int movesAtTheFail = fixture.Playing.Session.MovesMade.Value;

            bool wentOn = fixture.Navigator.WatchTheAdToItsReward();
            FailChoices earned = Shown(fixture.Navigator);
            fixture.Navigator.FailCardShown();
            bool asASpare = fixture.Navigator.TakeSpare();
            bool withASecondAd = fixture.Navigator.WatchTheAdToItsReward();
            bool beyondTheLimit = fixture.Navigator.TakeRewind(new MoveCount(3));
            string[] toldBeforeTheLength = fixture.Book.Told.ToArray();
            bool taken = fixture.Navigator.TakeRewind(new MoveCount(2));

            Assert.Equal((false, false, false, false, false, true), (beforeTheCard, wentOn, asASpare, withASecondAd, beyondTheLimit, taken));
            Assert.Same(offered, Assert.IsType<FailChoices.EarnedRewind>(earned).Offer);
            Assert.Equal(new[] { "shown 2 at 60", "ad Rewind Completed 1" }, toldBeforeTheLength);
            Assert.Equal(new[] { "shown 2 at 60", "ad Rewind Completed 1", "answered AdForRewind 2 at 60" }, fixture.Book.Told);
            Assert.Equal(movesAtTheFail - 2, fixture.Playing.Session.MovesMade.Value);
            Assert.Equal(new Gold(60), fixture.Navigator.Gold);
            Assert.False(fixture.Navigator.FailShown.HasValue);
            Assert.Equal(1, fixture.Book.FailScreensThisSession.Value);
        }

        [Fact]
        public void A_player_who_retries_with_an_ad_s_rewind_still_theirs_declines_the_screen_s_options()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, new FixedAnalyst(OnlyARewind));
            GameSession failed = fixture.Playing.Session;
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            _ = fixture.Navigator.WatchTheAdToItsReward();

            fixture.Navigator.Again();

            Assert.Equal(new[] { "shown 2 at 0", "ad Rewind Completed 1", "answered none at 0" }, fixture.Book.Told);
            Assert.Equal(1, fixture.Log.Told.Count(line => line == "end " + RecordingAttemptLog.Id(failed) + " slots_full"));
            Assert.False(fixture.Navigator.FailShown.HasValue);
        }

        [Fact]
        public void A_card_without_an_ad_counts_none_and_goes_on_with_nothing()
        {
            Fixture firstGame = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.InProgress, new FixedAnalyst(OnlyARewind));
            Fixture freeSpare = OwnerAt(5, new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));

            foreach (Fixture fixture in new[] { firstGame, freeSpare })
            {
                Lose(fixture.Playing);
                fixture.Navigator.FailCardShown();
                FailChoices before = Shown(fixture.Navigator);

                Assert.False(fixture.Navigator.WatchTheAdToItsReward());
                Assert.False(fixture.Navigator.TakeRewind(new MoveCount(1)));
                Assert.Same(before, Shown(fixture.Navigator));
                Assert.DoesNotContain(fixture.Book.Told, line => line.StartsWith("ad", StringComparison.Ordinal));
            }
        }

        [Fact]
        public void An_ad_closed_before_its_reward_brings_nothing_counts_for_nothing_and_can_be_watched_again()
        {
            var ads = new ScriptedRewardedAds();
            Fixture fixture = OwnerWith(ads);
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            FailChoices offered = Shown(fixture.Navigator);
            var told = new List<bool>();

            fixture.Navigator.WatchTheAd(told.Add);
            int toldWhileItShows = told.Count;
            ads.End(RewardedAdEnd.NotEarned);
            FailChoices afterwards = Shown(fixture.Navigator);
            fixture.Navigator.WatchTheAd(told.Add);
            ads.End(RewardedAdEnd.Earned);

            Assert.Equal(0, toldWhileItShows);
            Assert.Same(offered, afterwards);
            Assert.Equal(new[] { false, true }, told);
            Assert.Equal(2, ads.Shown);
            Assert.Equal(new[] { "shown 3 at 0", "ad Spare Completed 1", "answered AdForSpare at 0" }, fixture.Book.Told);
        }

        [Fact]
        public void An_ad_that_brought_nothing_leaves_the_card_once_no_other_is_loaded_and_the_book_hears_of_all_that_was_shown()
        {
            var ads = new ScriptedRewardedAds();
            Fixture fixture = OwnerWith(ads);
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            FailChoices offered = Shown(fixture.Navigator);
            var told = new List<bool>();

            fixture.Navigator.WatchTheAd(told.Add);
            ads.IsLoaded = false;
            ads.End(RewardedAdEnd.NotEarned);
            var left = Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator));
            fixture.Navigator.WatchTheAd(told.Add);
            fixture.Navigator.Again();

            Assert.Equal(new[] { PaidOption.SpareForGold, PaidOption.RewindForGold }, left.Paid);
            Assert.Equal(new MoveCount(2), left.RewindLimit);
            Assert.Equal(new[] { false, false }, told);
            Assert.Equal(1, ads.Shown);
            Assert.Same(offered, Assert.Single(fixture.Book.Answered));
        }

        [Fact]
        public void A_card_offers_no_ad_while_none_is_loaded()
        {
            Fixture fixture = OwnerWith(new ScriptedRewardedAds { IsLoaded = false });

            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            Assert.Equal(new[] { PaidOption.SpareForGold, PaidOption.RewindForGold }, Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator)).Paid);
        }

        [Fact]
        public void A_retry_after_the_spare_starts_afresh_with_the_level_s_own_bays_and_the_gold_still_spent()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            GameSession first = fixture.Playing.Session;
            int baysAtFirst = HudPicture.Of(first).Bays.Count;
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            _ = fixture.Navigator.TakeSpare();
            int baysWithTheSpare = HudPicture.Of(first).Bays.Count;

            fixture.Navigator.Again();

            GameSession retry = Assert.IsType<AppScreen.Playing>(fixture.Navigator.Screen).Session;
            Assert.NotSame(first, retry);
            Assert.Equal(baysAtFirst + 1, baysWithTheSpare);
            Assert.Equal(baysAtFirst, HudPicture.Of(retry).Bays.Count);
            Assert.False(retry.SpareUsed);
            Assert.Equal(0, retry.MovesMade.Value);
            Assert.Equal(new Outcome.InPlay(), retry.Outcome);
            Assert.Equal(new Gold(50), fixture.Navigator.Gold);
        }

        [Fact]
        public void An_attempt_that_went_on_fails_again_to_a_screen_of_its_own_with_no_spare_to_sell()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            Assert.True(fixture.Navigator.TakeSpare());

            LoseAgainAfterTheSpare(fixture.Playing.Session);
            fixture.Navigator.FailCardShown();

            var second = Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator));
            Assert.Equal(new[] { PaidOption.RewindForGold, PaidOption.AdForRewind }, second.Paid);
            Assert.Equal(new[] { "shown 3 at 200", "gold Spare 150 to 50", "answered SpareForGold at 200", "shown 2 at 50" }, fixture.Book.Told);
            Assert.Equal(2, fixture.Book.FailScreensThisSession.Value);
            Assert.Equal(2, fixture.Log.Told.Count(line => line.StartsWith("fail shown", StringComparison.Ordinal)));
            Assert.DoesNotContain(fixture.Log.Told, line => line.StartsWith("end", StringComparison.Ordinal));
        }

        [Fact]
        public void No_ad_is_offered_in_the_player_s_first_game()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.InProgress, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();

            var screen = Assert.IsType<FailChoices.Screen>(Shown(fixture.Navigator));

            Assert.Equal(new[] { PaidOption.SpareForGold, PaidOption.RewindForGold }, screen.Paid);
            Assert.False(fixture.Navigator.WatchTheAdToItsReward());
        }

        [Fact]
        public void The_fifth_fail_screen_of_a_game_session_shows_only_the_free_retry()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            fixture.Book.FailScreensThisSession = new OfferCount(3);

            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            FailChoices fourth = Shown(fixture.Navigator);
            fixture.Navigator.Again();
            AppScreen.Playing again = Assert.IsType<AppScreen.Playing>(fixture.Navigator.Screen);
            Lose(again);
            FailChoices fifth = Shown(fixture.Navigator);

            Assert.IsType<FailChoices.Screen>(fourth);
            Assert.IsType<FailChoices.RetryOnly>(fifth);
            Assert.Equal(4, fixture.Book.FailScreensThisSession.Value);
            Assert.Equal(1, fixture.Log.Told.Count(line => line.StartsWith("end", StringComparison.Ordinal)));
        }

        [Fact]
        public void Retry_after_a_screen_declines_its_options_and_ends_the_attempt_as_the_fail_once()
        {
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);
            fixture.Navigator.FailCardShown();
            GameSession failed = fixture.Playing.Session;

            fixture.Navigator.Again();
            fixture.Navigator.BackToList();

            Assert.Equal(new[] { "shown 3 at 0", "answered none at 0" }, fixture.Book.Told);
            Assert.Equal(1, fixture.Log.Told.Count(line => line == "end " + RecordingAttemptLog.Id(failed) + " slots_full"));
            Assert.IsType<AppScreen.LevelList>(fixture.Navigator.Screen);
        }

        [Fact]
        public void A_fail_nothing_can_let_go_on_ends_as_the_fail_at_the_player_s_choice_its_cause_worked_out_meanwhile()
        {
            Fixture fixture = OwnerAt(1, new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            GameSession failed = fixture.Playing.Session;
            Lose(fixture.Playing);
            FailChoices shown = Shown(fixture.Navigator);
            fixture.Navigator.FailCardShown();
            int endsBeforeTheChoice = fixture.Log.Told.Count(line => line.StartsWith("end", StringComparison.Ordinal));

            fixture.Navigator.Again();

            Assert.IsType<FailChoices.RetryOnly>(shown);
            Assert.Equal(0, endsBeforeTheChoice);
            Assert.Equal(new[] { "end " + RecordingAttemptLog.Id(failed) + " slots_full" }, fixture.Log.Told.Where(line => line.StartsWith("end", StringComparison.Ordinal)));
            Assert.Equal(new[] { "fail shown " + RecordingAttemptLog.Id(failed) + " up to 2" }, fixture.Log.Told.Where(line => line.StartsWith("fail shown", StringComparison.Ordinal)));
            Assert.Empty(fixture.Book.Told);
        }

        [Fact]
        public void A_broken_analysis_shows_only_the_free_retry_and_its_attempt_ends_as_the_fail_when_the_player_leaves()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(200), FirstGame.Completed, analyst);
            GameSession failed = fixture.Playing.Session;
            int decided = 0;
            fixture.Navigator.FailDecided = () => decided++;

            Lose(fixture.Playing);
            analyst.Break();
            fixture.Navigator.FailCardShown();
            FailChoices shown = Shown(fixture.Navigator);
            int endsBeforeTheChoice = fixture.Log.Told.Count(line => line.StartsWith("end", StringComparison.Ordinal));
            fixture.Navigator.BackToList();

            Assert.IsType<FailChoices.RetryOnly>(shown);
            Assert.Equal(1, decided);
            Assert.Empty(fixture.Book.Told);
            Assert.Equal(0, endsBeforeTheChoice);
            Assert.Equal(new[] { "end " + RecordingAttemptLog.Id(failed) + " slots_full" }, fixture.Log.Told.Where(line => line.StartsWith("end", StringComparison.Ordinal)));
            Assert.DoesNotContain(fixture.Log.Told, line => line.StartsWith("fail shown", StringComparison.Ordinal));
        }

        [Fact]
        public void Facts_that_come_in_after_the_level_was_left_change_nothing()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, analyst);
            int decided = 0;
            fixture.Navigator.FailDecided = () => decided++;

            Lose(fixture.Playing);
            fixture.Navigator.BackToList();
            analyst.Finish(NearMissAndRewind);

            Assert.Equal(0, decided);
            Assert.False(fixture.Navigator.FailShown.HasValue);
            Assert.Empty(fixture.Book.Told);
            Assert.Equal(1, fixture.Log.Told.Count(line => line.StartsWith("end", StringComparison.Ordinal)));
            Assert.IsType<AppScreen.LevelList>(fixture.Navigator.Screen);
        }

        [Fact]
        public void The_free_spare_of_Levels_5_to_11_is_had_when_its_card_shows_and_then_taken()
        {
            Fixture fixture = OwnerAt(5, new Gold(500), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind));
            Lose(fixture.Playing);

            Assert.IsType<FailChoices.FreeSpare>(Shown(fixture.Navigator));
            fixture.Navigator.FailCardShown();
            int hadAtTheCard = fixture.Saves.Written[^1].FreeSpares;
            bool taken = fixture.Navigator.TakeSpare();

            Assert.Equal(1, hadAtTheCard);
            Assert.True(taken);
            Assert.Equal(1, fixture.Saves.Written[^1].FreeSpares);
            Assert.Equal(new Gold(500), fixture.Navigator.Gold);
            Assert.Equal(new Outcome.InPlay(), fixture.Playing.Session.Outcome);
            Assert.Empty(fixture.Book.Told);
            Assert.False(fixture.Navigator.TakeSpare());
        }

        [Fact]
        public void A_player_who_had_both_free_spares_is_shown_only_the_free_retry_before_Level_12()
        {
            Fixture fixture = OwnerAt(5, new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind), freeSpares: 2);

            Lose(fixture.Playing);

            Assert.IsType<FailChoices.RetryOnly>(Shown(fixture.Navigator));
        }

        [Fact]
        public void A_win_pays_its_gold_and_ends_the_first_game()
        {
            Fixture fixture = OwnerAt(1, new Gold(7), FirstGame.InProgress, new FixedAnalyst(NearMissAndRewind));
            GameSession session = fixture.Playing.Session;

            Win(session);

            Gold paid = TestGold.ForWin(session.Entry, Stars.For(session.Peak, session.Entry.PeakPar), Option.None<StarRating>());
            Assert.Equal(new Gold(7 + paid.Value), fixture.Navigator.Gold);
            Assert.Equal(FirstGame.Completed, fixture.Saves.Written[^1].FirstGame);
            Assert.Equal(new[] { "gold Win " + paid.Value + " to " + (7 + paid.Value) }, fixture.Book.Told);
        }

        [Fact]
        public void The_Example_shows_nothing_on_a_fail_and_pays_nothing_for_a_win()
        {
            var analyst = new LaterAnalyst();
            Fixture fixture = OwnerAt(0, new Gold(0), FirstGame.InProgress, analyst);

            SessionTaps.TapAll(fixture.Playing.Session, 0, 3, 1, 8);
            FailChoices shown = Shown(fixture.Navigator);
            fixture.Navigator.Again();
            AppScreen.Playing again = Assert.IsType<AppScreen.Playing>(fixture.Navigator.Screen);
            Win(again.Session);

            Assert.IsType<FailChoices.RetryOnly>(shown);
            Assert.False(analyst.Asked);
            Assert.Equal(new Gold(0), fixture.Navigator.Gold);
            Assert.Equal(FirstGame.InProgress, fixture.Saves.Read().TryGet(out TestSave? kept) ? kept.FirstGame : FirstGame.Completed);
            Assert.Empty(fixture.Book.Told);
        }

        [Theory]
        [InlineData(false, "USD 50")]
        [InlineData(true, "gold_not_sold")]
        public void The_book_hears_what_the_prices_are_in_money_as_far_as_the_store_has_said(bool isSilent, string inMoney)
        {
            var book = new RecordingOfferBook();
            Navigator navigator = LostWithAShop(new ScriptedStore { IsSilent = isSilent }, book);

            navigator.FailCardShown();
            navigator.Again();

            Assert.Equal(new[] { inMoney, inMoney }, book.InMoney);
        }

        [Fact]
        public void An_answer_has_the_prices_its_card_showed_even_when_the_store_has_said_more_since()
        {
            var store = new ScriptedStore { HoldsAnswers = true };
            var book = new RecordingOfferBook();
            Navigator navigator = LostWithAShop(store, book);

            navigator.FailCardShown();
            store.LetOneAnswerCome();
            navigator.Again();

            Assert.True(navigator.WorthOf(TestGold.SparePrice).HasValue);
            Assert.Equal(new[] { "gold_not_sold", "gold_not_sold" }, book.InMoney);
        }

        /// <summary>The owner's navigator with a shop over this store, which was asked for its prices, as a level is lost.</summary>
        private static Navigator LostWithAShop(IAppStore store, IOfferBook book)
        {
            var navigator = new Navigator(
                new MemorySaves(TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(1))), new RecordingCatalogues().Load, TestOwner,
                new ManualClock(0), new RecordingAttemptLog(), book, new FixedAnalyst(NearMissAndRewind),
                Desks.None.With(new ShopDesk(new MemoryShopBooks(), store, () => DailySamples.Noon)));
            navigator.ComesToTheFront();
            navigator.Open(FirstPlainFrom(12));
            Lose(Assert.IsType<AppScreen.Playing>(navigator.Screen));
            return navigator;
        }

        /// <summary>The owner's navigator on form A with the save's gold, first game and free spares, the entry at this index open.</summary>
        private static Fixture OwnerAt(int index, Gold gold, FirstGame firstGame, IFailAnalyst analyst, int freeSpares = 0) =>
            OwnerAt(index, gold, firstGame, analyst, freeSpares, new AdsWatchedAtOnce());

        /// <summary>The owner without gold on the first plain level from Level 12, whose fail a spare and a rewind can win, and these ads.</summary>
        private static Fixture OwnerWith(IRewardedAds ads) =>
            OwnerAt(FirstPlainFrom(12), new Gold(0), FirstGame.Completed, new FixedAnalyst(NearMissAndRewind), freeSpares: 0, ads);

        private static Fixture OwnerAt(int index, Gold gold, FirstGame firstGame, IFailAnalyst analyst, int freeSpares, IRewardedAds ads)
        {
            var saves = new MemorySaves(new TestSave(new TestPlayer.Owner(TestForm.A), TestForms.PackOf(TestForm.A), new LevelNumber(1), gold, firstGame, freeSpares));
            var log = new RecordingAttemptLog();
            var book = new RecordingOfferBook();
            var navigator = new Navigator(
                saves, new RecordingCatalogues().Load, TestOwner, new ManualClock(0), log, book, analyst, Desks.None, Option.Some(ads));
            navigator.Open(index);
            return new Fixture(navigator, saves, log, book, Assert.IsType<AppScreen.Playing>(navigator.Screen));
        }

        /// <summary>The index of form A's first plain level at or after this level number: its rewind is fenced by no cover.</summary>
        private static int FirstPlainFrom(int level)
        {
            ReadOnlyArray<CatalogueEntry> entries = ShippedCatalogue.Entries(TestForm.A);
            for (int index = level; index < entries.Count; index++)
            {
                if (!entries[index].Level.Vehicles.Any(vehicle => vehicle.StartsCovered))
                {
                    return index;
                }
            }

            throw new Xunit.Sdk.XunitException("Form A has no plain level from Level " + level + ".");
        }

        private static void Lose(AppScreen.Playing playing)
        {
            LosingOrders.Play(playing.Session, LosingOrders.For(playing.Session.Entry));
            Assert.IsType<Outcome.Failed>(playing.Session.Outcome);
        }

        /// <summary>Loses the session's level again, after the spare let its attempt go on from the losing order's fail.</summary>
        private static void LoseAgainAfterTheSpare(GameSession session)
        {
            IReadOnlyList<PieceId> first = LosingOrders.For(session.Entry);
            IReadOnlyList<PieceId> again = LosingOrders.From(session.Entry, probe =>
            {
                LosingOrders.Play(probe, first);
                Assert.True(probe.TakeSpare());
            });

            LosingOrders.Play(session, again);
            Assert.IsType<Outcome.Failed>(session.Outcome);
        }

        private static void Win(GameSession session)
        {
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(session.Entry.Level, session.Entry.Level.Bays.AsCapacity, new NodeBudget(500_000)));
            foreach (Exit exit in found.Path)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.Equal(new Outcome.Won(), session.Outcome);
        }

        private static FailChoices Shown(Navigator navigator) =>
            navigator.FailShown.TryGet(out FailChoices? choices) ? choices : throw new Xunit.Sdk.XunitException("No fail shows its choices.");

        private sealed class Fixture
        {
            public Fixture(Navigator navigator, MemorySaves saves, RecordingAttemptLog log, RecordingOfferBook book, AppScreen.Playing playing)
            {
                Navigator = navigator;
                Saves = saves;
                Log = log;
                Book = book;
                Playing = playing;
            }

            public Navigator Navigator { get; }

            public MemorySaves Saves { get; }

            public RecordingAttemptLog Log { get; }

            public RecordingOfferBook Book { get; }

            /// <summary>The level the fixture opened: its first session, whatever the navigator plays later.</summary>
            public AppScreen.Playing Playing { get; }
        }
    }
}
