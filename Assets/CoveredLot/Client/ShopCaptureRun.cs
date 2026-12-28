using System.Collections;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine.UIElements;
using static CoveredLot.Client.CaptureRun;
using static CoveredLot.Client.LeagueCaptureRun;
using static CoveredLot.Client.TicketCaptureRun;

namespace CoveredLot.Client
{
    /// <summary>
    /// The shop's captures, a development run (DevRun.ShopCaptures, Q199), in the windows of the paper tickets'
    /// (<see cref="TicketCaptureRun"/>): the home with its gold plate, new and played; each of <see cref="ShopSamples"/>, a page
    /// longer than its window scrolled to its end too; what the development build's store asks; and what that build shows in
    /// place of an ad between two levels. A release build never runs it.
    /// </summary>
    public static class ShopCaptureRun
    {
        /// <summary>How long a page that waits for the store takes to say so, and a little more, in seconds.</summary>
        private const float UntilThePageSaysItAsks = 1f;

        /// <summary>The place in the owner's list of the level the ad lies over.</summary>
        private const int TheLevelUnderTheAd = 1;

        private static readonly (ShopSample Sample, string Name)[] Pages =
        {
            (ShopSample.Page, "shop"), (ShopSample.BeforeTheStarterPack, "shop-early"), (ShopSample.PackBought, "shop-pack-bought"),
            (ShopSample.AdsRemoved, "shop-ads-removed"), (ShopSample.Owned, "shop-owned"), (ShopSample.LongPrices, "shop-long-prices"),
            (ShopSample.Asking, "shop-asking"), (ShopSample.NoAnswer, "shop-offline"), (ShopSample.AtTheStore, "shop-at-the-store"),
            (ShopSample.Restored, "shop-restored"), (ShopSample.NothingMissing, "shop-nothing-missing"), (ShopSample.StoreSilent, "shop-store-silent"),
            (ShopSample.PaidLater, "shop-paid-later"),
            (ShopSample.Skin, "shop-skin"), (ShopSample.SkinInReach, "shop-skin-reach"), (ShopSample.SkinAtLongPrices, "shop-skin-long-price"),
            (ShopSample.SkinGot, "shop-skin-got"),
            (ShopSample.Ground, "shop-ground"), (ShopSample.GroundOfAHundred, "shop-ground-marble"), (ShopSample.GroundOfAYear, "shop-ground-brass"),
            (ShopSample.GroundEarned, "shop-earned"), (ShopSample.GroundOfAMonthEarned, "shop-earned-timber"), (ShopSample.GroundOfAYearEarned, "shop-earned-brass"),
            (ShopSample.GroundInUse, "shop-ground-in-use"),
        };

        public static IEnumerator Run(UIDocument document, string folder) =>
            InEachWindow(document, folder, (shot, window) => Shop(document, shot, folder, window));

        private static IEnumerator Shop(UIDocument document, Shooter shot, string folder, Window window)
        {
            yield return Homes(document, shot, folder, window);
            yield return AtTheTestStore(document, shot, folder, window);
            yield return AtTheTestAd(document, shot, folder, window);
            foreach ((ShopSample sample, string name) in Pages)
            {
                Navigator navigator = PlayerOn(sample, folder);
                ScreenHost host = Host(document, navigator, window);
                yield return Settled(host);
                if (sample is ShopSample.Asking or ShopSample.AtTheStore)
                {
                    yield return Wait(UntilThePageSaysItAsks);
                }

                yield return shot.Take(window.Name + "-" + name);
                if (host.Shop.Q<ScrollView>() is { } scroll && navigator.Screen is AppScreen.Shop && scroll.verticalScroller.highValue > 0f)
                {
                    ScrollToTheEnd(scroll);
                    yield return Settled(host);
                    yield return shot.Take(window.Name + "-" + name + "-end");
                }
            }
        }

        /// <summary>The home while its two tickets are new, and once they have been seen, each with the shop's starter pack still unseen.</summary>
        private static IEnumerator Homes(UIDocument document, Shooter shot, string folder, Window window)
        {
            Navigator seen = PlayerWith(DailySample.Solved, DuelSample.Page, ShopSample.Page, folder);
            seen.ShowDuels();
            seen.LeaveDuels();
            foreach ((Navigator navigator, string name) in new[]
            {
                (PlayerWith(DailySample.FirstDay, DuelSample.FirstVisit, ShopSample.Page, folder), "home-fresh"),
                (seen, "home-played"),
            })
            {
                ScreenHost home = Host(document, navigator, window);
                yield return Wait(0.9f);
                yield return AtRest(home.Home, StyleNames.PlayButton);
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        /// <summary>A development build's store asking about the starter pack, on its slip over the shop.</summary>
        private static IEnumerator AtTheTestStore(UIDocument document, Shooter shot, string folder, Window window)
        {
            var store = new TestStore(DailySamples.Noon);
            Navigator navigator = PlayerWith(DailySample.Solved, DuelSample.Page, ShopSamples.SaveOf(ShopSample.Page), ShopSamples.DeskOver(store), folder);
            ScreenHost host = Host(document, ScreenHost.ForCaptures(navigator, new GameOnlySharing(), Option.Some(store)), window);
            navigator.ShowShop();
            navigator.Buy(StoreProduct.StarterPack);
            host.Repaint();
            yield return Settled(host);
            yield return shot.Take(window.Name + "-shop-test-store");
        }

        /// <summary>The navigator of the design's player on the sample's page, with the days they have solved in it.</summary>
        private static Navigator PlayerOn(ShopSample sample, string folder)
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = ShopSamples.DailyOf(sample, texts);
            Navigator navigator = PlayerWith(
                daily, LeagueSamples.DeskBeside(DailySample.NotPlayed, daily), DuelSamples.DeskOf(DuelSample.Page, texts), ShopSamples.SaveOf(sample), ShopSamples.DeskOf(sample), folder);
            ShopSamples.Open(sample, navigator);

            return navigator;
        }

        /// <summary>A development build's ad between two levels, on its slip over a level, and then one that the player chose, once its reward is due.</summary>
        private static IEnumerator AtTheTestAd(UIDocument document, Shooter shot, string folder, Window window)
        {
            var ads = new TestAds();
            Navigator navigator = PlayerWith(DailySample.Solved, DuelSample.Page, ShopSample.Page, folder);
            navigator.Open(TheLevelUnderTheAd);
            ScreenHost host = Host(document, navigator, window);
            host.ShowAdsOf(ads);
            yield return Settled(host);
            ads.Show(opened: () => { }, closed: () => { });
            yield return Settled(host);
            yield return shot.Take(window.Name + "-test-ad");

            ads.Close();
            ads.Show(ended: _ => { });
            yield return Settled(host);
            yield return shot.Take(window.Name + "-test-ad-rewarded");
        }

        /// <summary>The navigator of the design's player with the day, their duels and their shop standing so, at their home.</summary>
        private static Navigator PlayerWith(DailySample day, DuelSample duels, ShopSample shop, string folder) =>
            PlayerWith(day, duels, ShopSamples.SaveOf(shop), ShopSamples.DeskOf(shop), folder);

        private static Navigator PlayerWith(DailySample day, DuelSample duels, TestSave save, ShopDesk shop, string folder)
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = DailySamples.DeskOf(day, texts);
            return PlayerWith(daily, LeagueSamples.DeskBeside(day, daily), DuelSamples.DeskOf(duels, texts), save, shop, folder);
        }

        private static Navigator PlayerWith(DailyDesk daily, LeagueDesk league, DuelDesk duels, TestSave save, ShopDesk shop, string folder) =>
            PlayerOver(save, Desks.None.With(daily).With(league).With(duels).With(shop), folder);
    }
}
