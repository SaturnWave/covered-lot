using System;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's ads between levels (K8, K24, Q32 to Q35, Q122, Q124). One may come once a level of the campaign is won,
    /// before the win's card (<see cref="AdComesNext"/>), as often as the engine's rules let it (<see cref="AdDesk"/>). None
    /// comes after a fail, after the Example, or after a try at the Daily Lot or in a duel, and a player who leaves the level
    /// before its card has none. The ad network's own form, where the law wants one, comes on the home page alone
    /// (<see cref="AdFormComesNow"/>).
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The ads between levels; None for a navigator made without them.</summary>
        private readonly Option<AdDesk> _adDesk;

        /// <summary>
        /// The ad that the rules let follow the win on screen, until it comes or the player leaves the level: the level won, and
        /// the counts with which they let it.
        /// </summary>
        private Option<(LevelId Won, InterstitialCapState Caps)> _adAfterTheWin;

        /// <summary>The ads between levels: a tester has none, as they have no shop, whose Remove Ads ends them.</summary>
        private Option<AdDesk> OpenAds => HasMoreThanLevels ? _adDesk : Option.None<AdDesk>();

        /// <summary>Whether an ad comes now, between the win on screen and its card: the rules let one come, and one is loaded.</summary>
        public bool AdComesNext => _adAfterTheWin.HasValue && OpenAds.TryGet(out AdDesk? desk) && desk.IsLoaded;

        /// <summary>Shows the ad that comes after the win on screen (<see cref="AdComesNext"/>), once a win. Without one it only tells that the game shows.</summary>
        /// <param name="closed">Told once the game shows again.</param>
        public void ShowTheAd(Action closed)
        {
            Option<(LevelId Won, InterstitialCapState Caps)> next = AdComesNext ? _adAfterTheWin : default;
            _adAfterTheWin = default;
            if (next.TryGet(out (LevelId Won, InterstitialCapState Caps) ad) && OpenAds.TryGet(out AdDesk? desk))
            {
                desk.Show(opened: at => _book.AdShownAfter(ad.Won, ad.Caps, at), closed: closed);
            }
            else
            {
                closed();
            }
        }

        /// <summary>
        /// Whether the ad network's form comes now (K24): it is due, and the player is on the home page with no card over it. It
        /// never comes in a level, nor between a win and the next one.
        /// </summary>
        public bool AdFormComesNow =>
            OpenAds.TryGet(out AdDesk? desk) && desk.FormIsDue && Screen is AppScreen.Home && !LivesCardNow().HasValue;

        /// <summary>Whether the settings offer the way back to what the player answered the ad network.</summary>
        public bool HasAdOptions => OpenAds.TryGet(out AdDesk? desk) && desk.HasOptions;

        /// <summary>Shows the ad network's form. Unless it comes now (<see cref="AdFormComesNow"/>), this changes nothing.</summary>
        public void ShowTheAdForm()
        {
            if (AdFormComesNow && OpenAds.TryGet(out AdDesk? desk))
            {
                desk.ShowForm();
            }
        }

        /// <summary>Shows the ad network's form anew, for the player to change their answer. Without one (<see cref="HasAdOptions"/>) this changes nothing.</summary>
        public void ShowTheAdOptions()
        {
            if (HasAdOptions && OpenAds.TryGet(out AdDesk? desk))
            {
                desk.ShowOptions();
            }
        }

        /// <summary>The stage of the level that the player is at: the onboarding ends with Level 20 (Q124).</summary>
        private OnboardingStage StageNow => IsPastLevel20 ? OnboardingStage.Completed : OnboardingStage.InProgress;

        private Spending SpendingNow => OpenShop.TryGet(out ShopDesk? shop) ? shop.Spending : Spending.None;

        private AdCount RewardedAdsToday => _book.AdCap(_firstGame, AdsOfNoAttempt).ThisUtcDay;

        /// <summary>
        /// Has the ad network begin once ads are near, and load ahead what may come before long. They are near from Level 12 on,
        /// whose fail is the first thing that offers one: until then the game tells the network nothing, not even that it runs.
        /// For the owner, who may open any level, they always are.
        /// </summary>
        private void LookAheadForAds()
        {
            bool areNear = !PlaysInOrder || _next.Value >= Onboarding.FirstOfferLevel.Value;
            if (!areNear || !OpenAds.TryGet(out AdDesk? desk))
            {
                return;
            }

            desk.LookAhead(StageNow, SpendingNow, RewardedAdsToday);
            if (_rewardedAds.TryGet(out IRewardedAds? rewarded))
            {
                rewarded.LoadOne();
            }
        }

        /// <summary>A level of the campaign is won, and the save has it: it counts toward the next ad, and the rules say whether one may follow it.</summary>
        /// <param name="won">The level.</param>
        /// <param name="onboarding">Whether it belonged to the onboarding.</param>
        private void CountTheWinForAds(CatalogueEntry won, OnboardingStage onboarding)
        {
            if (!OpenAds.TryGet(out AdDesk? desk) || !won.Listing.TryGet(out LevelListing? listing))
            {
                return;
            }

            desk.LevelWon();
            _adAfterTheWin = desk.AfterTheWin(onboarding, SpendingNow, RewardedAdsToday).TryGet(out InterstitialCapState? caps)
                ? Option.Some((listing.Reference.Level, caps))
                : default;
        }

        /// <summary>The player has watched a rewarded ad for as long as its reward asks: the book counts it, and for a while no ad comes between levels.</summary>
        private void RewardedAdWatched(AdGrant grant, AdCount thisAttempt)
        {
            _book.AdWatched(grant, _firstGame, thisAttempt);
            if (OpenAds.TryGet(out AdDesk? desk))
            {
                desk.RewardedAdWatched();
            }
        }
    }
}
