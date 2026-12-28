using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
using PuzzleCore;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The ads between levels on the phone (AdDesk), by the engine's rules (K8, K24, Q33, Q34, Q124): none in the first 72
    /// hours or in the onboarding, none for a week after a purchase or for five minutes after a rewarded ad, none for the rest
    /// of a UTC day that had three rewarded ones or six of its own, and between two of them four minutes and three won levels.
    /// The book is kept as each thing happens, and only then, and a clock put back only holds an ad back.
    /// </summary>
    public sealed class AdDeskTests
    {
        private const long Minute = 60;

        private const long Hour = 60 * Minute;

        private const long Day = 24 * Hour;

        /// <summary>2026-12-23 12:00 UTC, twelve hours before the UTC day ends.</summary>
        private const long Noon = 1_798_027_200;

        private readonly ScriptedAds _ads = new();

        private long _now = Noon;

        [Fact]
        public void The_first_start_on_the_phone_is_kept_at_once_and_never_moves()
        {
            var books = new MemoryAdBooks();

            _ = DeskOver(books);
            _now += Day;
            _ = DeskOver(books);

            AdBook book = Assert.Single(books.Written);
            Assert.Equal(new UtcInstant(Noon), book.FirstLaunch);
            Assert.False(book.Last.HasValue || book.LastRewarded.HasValue);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData((72 * Hour) - 1, false)]
        [InlineData(72 * Hour, true)]
        public void None_comes_in_the_first_72_hours(long later, bool mayCome)
        {
            AdDesk desk = DeskOver(new MemoryAdBooks());

            _now += later;

            Assert.Equal(mayCome, MayFollow(desk));
        }

        [Theory]
        [InlineData(OnboardingStage.InProgress, false)]
        [InlineData(OnboardingStage.Completed, true)]
        public void None_comes_in_the_onboarding(OnboardingStage onboarding, bool mayCome) =>
            Assert.Equal(mayCome, StartedLongAgo().AfterTheWin(onboarding, Spending.None, new AdCount(0)).HasValue);

        [Theory]
        [InlineData(0, false)]
        [InlineData((7 * Day) - 1, false)]
        [InlineData(7 * Day, true)]
        public void None_comes_for_a_week_after_a_purchase(long later, bool mayCome)
        {
            AdDesk desk = StartedLongAgo();
            Spending spending = HavingBought(StoreProduct.SmallGold);

            _now += later;

            Assert.Equal(mayCome, desk.AfterTheWin(OnboardingStage.Completed, spending, new AdCount(0)).HasValue);
        }

        [Theory]
        [InlineData(StoreProduct.RemoveAds)]
        [InlineData(StoreProduct.MediumGold)]
        [InlineData(StoreProduct.SmallGold, StoreProduct.StarterPack, StoreProduct.SmallGold)]
        public void None_ever_comes_once_Remove_Ads_or_its_price_in_other_things_is_paid(params StoreProduct[] products)
        {
            AdDesk desk = StartedLongAgo();
            Spending spending = HavingBought(products);

            _now += 100 * Day;

            Assert.False(desk.AfterTheWin(OnboardingStage.Completed, spending, new AdCount(0)).HasValue);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData((5 * Minute) - 1, false)]
        [InlineData(5 * Minute, true)]
        public void None_comes_for_five_minutes_after_a_rewarded_ad(long later, bool mayCome)
        {
            MemoryAdBooks books = LongAgo();
            DeskOver(books).RewardedAdWatched();

            _now += later;

            Assert.Equal(mayCome, MayFollow(DeskOver(books)));
            Assert.Equal(Option.Some(new UtcInstant(Noon)), Assert.Single(books.Written).LastRewarded);
        }

        [Theory]
        [InlineData(2, true)]
        [InlineData(3, false)]
        public void The_third_rewarded_ad_of_a_day_ends_the_ads_between_levels_for_it(int watched, bool mayCome) =>
            Assert.Equal(mayCome, StartedLongAgo().AfterTheWin(OnboardingStage.Completed, Spending.None, new AdCount(watched)).HasValue);

        [Theory]
        [InlineData(4 * Minute, 3, true)]
        [InlineData((4 * Minute) - 1, 3, false)]
        [InlineData(4 * Minute, 2, false)]
        [InlineData(3 * Hour, 0, false)]
        public void Four_minutes_and_three_won_levels_lie_between_two(long later, int won, bool mayCome)
        {
            MemoryAdBooks books = LongAgo();
            AdDesk desk = DeskOver(books);
            ShowOne(desk);

            Win(desk, won);
            _now += later;

            Assert.Equal((mayCome, mayCome), (MayFollow(desk), MayFollow(DeskOver(books))));
        }

        [Fact]
        public void Six_come_in_a_UTC_day_at_most_and_the_next_day_counts_anew()
        {
            MemoryAdBooks books = LongAgo();
            AdDesk desk = DeskOver(books);
            for (int shown = 1; shown <= 6; shown++)
            {
                Assert.True(MayFollow(desk));
                ShowOne(desk);
                Win(desk, 3);
                _now += Hour;
            }

            _now = Noon + (12 * Hour) - 1;
            bool atTheDaySEnd = MayFollow(desk);
            _now++;
            bool onTheNextDay = MayFollow(desk);
            ShowOne(desk);

            Assert.Equal((false, true), (atTheDaySEnd, onTheNextDay));
            Assert.Equal(1, LastIn(books).ThatDay.Value);
        }

        [Fact]
        public void An_ad_counts_from_the_moment_it_is_to_cover_the_game()
        {
            MemoryAdBooks books = LongAgo();
            AdDesk desk = DeskOver(books);
            var openedAt = new List<UtcInstant>();
            int closed = 0;

            desk.Show(openedAt.Add, () => closed++);
            (int written, int closedMeanwhile) = (books.Written.Count, closed);
            _ads.Close();

            Assert.Equal((1, 0, 1), (written, closedMeanwhile, closed));
            Assert.Equal(new[] { new UtcInstant(Noon) }, openedAt);
            Assert.Equal((new UtcInstant(Noon), 0, 1), (LastIn(books).OpenedAt, LastIn(books).LevelsWonSince.Value, LastIn(books).ThatDay.Value));
        }

        [Fact]
        public void An_ad_that_does_not_open_is_taken_back_and_the_game_goes_on()
        {
            MemoryAdBooks books = LongAgo();
            AdDesk desk = DeskOver(books);
            _ads.Opens = false;
            var openedAt = new List<UtcInstant>();
            int closed = 0;

            desk.Show(openedAt.Add, () => closed++);

            Assert.Equal(1, closed);
            Assert.Empty(openedAt);
            Assert.False(books.Written[^1].Last.HasValue);
            Assert.True(MayFollow(desk));
        }

        [Fact]
        public void Won_levels_count_from_the_first_ad_on()
        {
            MemoryAdBooks books = LongAgo();
            AdDesk desk = DeskOver(books);

            Win(desk, 30);
            int writtenBefore = books.Written.Count;
            ShowOne(desk);
            Win(desk, 2);

            Assert.Equal((0, 2), (writtenBefore, LastIn(books).LevelsWonSince.Value));
        }

        /// <summary>Each part of the book is written over the others' last state: none may lose what another keeps.</summary>
        [Fact]
        public void A_rewarded_ad_and_the_wins_after_it_leave_what_the_book_knows_of_the_last_ad()
        {
            MemoryAdBooks books = LongAgo();
            AdDesk desk = DeskOver(books);
            ShowOne(desk);
            _now += Minute;
            desk.RewardedAdWatched();
            Win(desk, 3);

            _now += 4 * Minute;
            bool withinFiveMinutesOfTheRewardedOne = MayFollow(desk);
            _now += Minute;

            Assert.Equal((false, true), (withinFiveMinutesOfTheRewardedOne, MayFollow(desk)));
            Assert.Equal((new UtcInstant(Noon), 3, 1), (LastIn(books).OpenedAt, LastIn(books).LevelsWonSince.Value, LastIn(books).ThatDay.Value));
            Assert.Equal(Option.Some(new UtcInstant(Noon + Minute)), books.Written.Last().LastRewarded);
        }

        [Fact]
        public void One_is_loaded_ahead_where_it_may_come_now_or_after_a_few_minutes_or_wins()
        {
            AdDesk desk = StartedLongAgo();
            bool mayCome = LoadsOneAhead(desk);
            ShowOne(desk);
            bool soonAfterOne = LoadsOneAhead(desk);
            _now += 4 * Minute;
            bool beforeThreeWins = LoadsOneAhead(desk);
            AdDesk afterARewardedOne = StartedLongAgo();
            afterARewardedOne.RewardedAdWatched();

            Assert.Equal((true, true, true, true), (mayCome, soonAfterOne, beforeThreeWins, LoadsOneAhead(afterARewardedOne)));
        }

        [Fact]
        public void None_is_loaded_ahead_for_a_player_to_whom_none_comes_today()
        {
            AdDesk desk = StartedLongAgo();

            Assert.False(LoadsOneAhead(DeskOver(new MemoryAdBooks())), "on the first day");
            Assert.False(LoadsOneAhead(desk, OnboardingStage.InProgress), "in the onboarding");
            Assert.False(LoadsOneAhead(desk, spending: Option.Some(HavingBought(StoreProduct.RemoveAds))), "with Remove Ads");
            Assert.False(LoadsOneAhead(desk, spending: Option.Some(HavingBought(StoreProduct.SmallGold))), "in the week after a purchase");
            Assert.False(LoadsOneAhead(desk, rewardedAdsToday: Interstitials.RewardedAdDayLimit), "after the day's rewarded ads");
        }

        [Fact]
        public void A_clock_put_back_only_holds_an_ad_back()
        {
            AdDesk new72HoursAgo = DeskOver(new MemoryAdBooks());
            MemoryAdBooks books = LongAgo();
            AdDesk afterAnAd = DeskOver(books);
            ShowOne(afterAnAd);
            Win(afterAnAd, 3);
            AdDesk afterARewardedOne = StartedLongAgo();
            afterARewardedOne.RewardedAdWatched();
            Spending spending = HavingBought(StoreProduct.SmallGold);

            _now -= 30 * Day;
            bool[] whileItIsWrong =
            {
                MayFollow(new72HoursAgo), MayFollow(afterAnAd), MayFollow(afterARewardedOne),
                StartedLongAgo().AfterTheWin(OnboardingStage.Completed, spending, new AdCount(0)).HasValue,
            };
            _now += 38 * Day;
            bool[] onceItIsRight =
            {
                MayFollow(new72HoursAgo), MayFollow(afterAnAd), MayFollow(afterARewardedOne),
                StartedLongAgo().AfterTheWin(OnboardingStage.Completed, spending, new AdCount(0)).HasValue,
            };

            Assert.All(whileItIsWrong, Assert.False);
            Assert.All(onceItIsRight, Assert.True);
        }

        private AdDesk DeskOver(MemoryAdBooks books) => new(books, _ads, new NoAdConsent(), Now);

        /// <summary>The desk of a phone the game started on long ago, with no ad since.</summary>
        private AdDesk StartedLongAgo() => DeskOver(LongAgo());

        private static MemoryAdBooks LongAgo() => MemoryAdBooks.Keeping("\"firstLaunch\":1700000000");

        private UtcInstant Now() => new(_now);

        /// <summary>Whether an ad may follow a win of a player past the onboarding who has bought nothing and watched no rewarded ad today.</summary>
        private static bool MayFollow(AdDesk desk) => desk.AfterTheWin(OnboardingStage.Completed, Spending.None, new AdCount(0)).HasValue;

        /// <summary>Whether the desk has one loaded as it looks ahead, for a player past the onboarding who has bought nothing and watched no rewarded ad today.</summary>
        private bool LoadsOneAhead(
            AdDesk desk, OnboardingStage onboarding = OnboardingStage.Completed, Option<Spending> spending = default, int rewardedAdsToday = 0)
        {
            int before = _ads.Wanted;
            desk.LookAhead(onboarding, spending.Or(Spending.None), new AdCount(rewardedAdsToday));
            return _ads.Wanted > before;
        }

        private void ShowOne(AdDesk desk)
        {
            desk.Show(_ => { }, () => { });
            _ads.Close();
        }

        private static void Win(AdDesk desk, int levels)
        {
            for (int won = 0; won < levels; won++)
            {
                desk.LevelWon();
            }
        }

        private static LastAd LastIn(MemoryAdBooks books) =>
            books.Written.Last().Last.TryGet(out LastAd? last) ? last : throw new Xunit.Sdk.XunitException("No ad is in the book.");

        /// <summary>The spending of a player who has bought these at the phone's time now.</summary>
        private Spending HavingBought(params StoreProduct[] products)
        {
            var shop = new ShopDesk(new MemoryShopBooks(), new ScriptedStore(), Now);
            foreach (StoreProduct product in products)
            {
                shop.Buy(product, _ => { });
            }

            return shop.Spending;
        }
    }
}
