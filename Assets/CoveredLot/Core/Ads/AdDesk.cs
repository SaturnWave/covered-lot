using System;
using CoveredLot.Core.Shop;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using SharedClient;

namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// The ads between levels on the phone (K8, K24, Q32 to Q35). The engine's rules decide whether one may come
    /// (<see cref="Interstitials"/>); the desk keeps the times and the counts they ask for in its book (<see cref="AdBook"/>)
    /// and shows the ad. The navigator tells it of each level won and of each rewarded ad watched. For every kind of ad it has
    /// the network ask the player what it must (<see cref="IAdConsent"/>).
    /// <list type="bullet">
    /// <item><description>An ad counts from the moment it is to cover the game, so a game that the player closes over it has had
    /// it all the same. One that did not open is taken back.</description></item>
    /// <item><description>The time is the phone's own. A clock put back counts as no time passed, which can only hold an ad
    /// back.</description></item>
    /// </list>
    /// </summary>
    public sealed class AdDesk
    {
        private readonly IAdBooks _books;
        private readonly IAdsBetweenLevels _ads;
        private readonly IAdConsent _consent;
        private readonly Func<UtcInstant> _now;

        private AdBook _book;
        private bool _formHasCome;

        /// <summary>The desk of a game that starts now. Its first start on this phone is in the book at once.</summary>
        /// <param name="books">Where the book is kept.</param>
        /// <param name="ads">Where the ads come from.</param>
        /// <param name="consent">What the network of all the game's ads asks of the player.</param>
        /// <param name="now">The phone's clock.</param>
        public AdDesk(IAdBooks books, IAdsBetweenLevels ads, IAdConsent consent, Func<UtcInstant> now)
        {
            _books = books;
            _ads = ads;
            _consent = consent;
            _now = now;
            if (books.Read().TryGet(out AdBook? kept))
            {
                _book = kept;
            }
            else
            {
                _book = AdBook.StartedAt(now());
                books.Write(_book);
            }
        }

        /// <summary>Whether an ad is loaded, so that it can show at once.</summary>
        public bool IsLoaded => _ads.IsLoaded;

        /// <summary>Whether the network's form waits for the player. It comes once a start of the game at most, so one that did not open waits for the next.</summary>
        public bool FormIsDue => !_formHasCome && _consent.FormIsDue;

        /// <summary>Whether the settings offer the player the way back to what they answered the network.</summary>
        public bool HasOptions => _consent.HasOptions;

        /// <summary>
        /// Ads of any kind are near: the network may ask what it must (<see cref="IAdConsent.Begin"/>). And where one could follow
        /// a win before long, it loads one ahead. For a player to whom none comes, as they have removed the ads, it loads none.
        /// </summary>
        /// <param name="onboarding">Whether the level that the player is at belongs to the onboarding.</param>
        /// <param name="spending">What the player has spent.</param>
        /// <param name="rewardedAdsToday">The rewarded ads watched so far this UTC day.</param>
        public void LookAhead(OnboardingStage onboarding, Spending spending, AdCount rewardedAdsToday)
        {
            _consent.Begin();
            if (IsNear(SlotAfterAWin(onboarding, spending, CapsNow(spending, rewardedAdsToday))))
            {
                _ads.LoadOne();
            }
        }

        /// <summary>Shows the network's form that is due.</summary>
        public void ShowForm()
        {
            _formHasCome = true;
            _consent.ShowForm();
        }

        /// <summary>Shows the network's form anew, for the player to change their answer.</summary>
        public void ShowOptions() => _consent.ShowOptions();

        /// <summary>The player has won a level of the campaign, a new one or one they had passed: it counts toward the next ad.</summary>
        public void LevelWon()
        {
            AdBook after = _book.WithLevelWon();
            if (!ReferenceEquals(after, _book))
            {
                Keep(after);
            }
        }

        /// <summary>The player has watched a rewarded ad to its end: no ad comes between levels for a while.</summary>
        public void RewardedAdWatched() => Keep(_book.WithRewardedAdAt(_now()));

        /// <summary>
        /// The counts with which the rules let an ad follow the level that the player has just won, which has been counted
        /// (<see cref="LevelWon"/>). None when they let none.
        /// </summary>
        /// <param name="onboarding">Whether the level belonged to the onboarding, where no ad comes (Q124).</param>
        /// <param name="spending">What the player has spent, which may have removed the ads, or hold them back for some days.</param>
        /// <param name="rewardedAdsToday">The rewarded ads watched so far this UTC day.</param>
        public Option<InterstitialCapState> AfterTheWin(OnboardingStage onboarding, Spending spending, AdCount rewardedAdsToday)
        {
            InterstitialCapState caps = CapsNow(spending, rewardedAdsToday);
            return SlotAfterAWin(onboarding, spending, caps) is InterstitialSlot.Show ? Option.Some(caps) : Option.None<InterstitialCapState>();
        }

        /// <summary>Shows the ad that is loaded.</summary>
        /// <param name="opened">Told that the ad covers the game, and since when. That may be told only once the game shows again.</param>
        /// <param name="closed">Told once the game shows again, also when the ad did not open.</param>
        public void Show(Action<UtcInstant> opened, Action closed)
        {
            AdBook before = _book;
            UtcInstant at = _now();
            bool hasOpened = false;
            Keep(_book.WithAdAt(at));
            _ads.Show(
                opened: () =>
                {
                    hasOpened = true;
                    opened(at);
                },
                closed: () =>
                {
                    if (!hasOpened)
                    {
                        Keep(before);
                    }

                    closed();
                });
        }

        /// <summary>What the engine's rules say, with these counts, to an ad after a level of the campaign that is won now.</summary>
        private static InterstitialSlot SlotAfterAWin(OnboardingStage onboarding, Spending spending, InterstitialCapState caps) =>
            Interstitials.After(new LevelEndContext(PlayMode.Campaign, new Outcome.Won(), onboarding, spending.Ads, caps));

        private InterstitialCapState CapsNow(Spending spending, AdCount rewardedAdsToday)
        {
            UtcInstant now = _now();

            // The first days begin at the game's first start on this phone (Q122). An account that Google Play Games brings from
            // an earlier phone is older, but its age takes a call of its own, so its player has the first days here once more.
            return new InterstitialCapState(
                SinceAccountCreated: Option.None<Duration>(),
                SinceFirstLaunch: Between(_book.FirstLaunch, now),
                LastInterstitial: _book.Last.TryGet(out LastAd? last)
                    ? Option.Some(new SinceLastInterstitial(Between(last.OpenedAt, now), last.LevelsWonSince))
                    : Option.None<SinceLastInterstitial>(),
                SinceLastPurchase: Since(spending.LastPurchase, now),
                SinceLastRewardedAd: Since(_book.LastRewarded, now),
                InterstitialsThisUtcDay: _book.AdsOn(now.Day),
                RewardedAdsThisUtcDay: rewardedAdsToday);
        }

        /// <summary>Whether an ad may come now, or after a few minutes or wins. Every other rule holds one back for a day at least, or for good.</summary>
        private static bool IsNear(InterstitialSlot slot) =>
            slot is InterstitialSlot.Show
            || (slot is InterstitialSlot.Skip skip
                && skip.Reason is InterstitialSkipReason.RecentRewardedAd
                    or InterstitialSkipReason.TooSoonAfterLastInterstitial
                    or InterstitialSkipReason.TooFewWinsSinceLastInterstitial);

        private static Option<Duration> Since(Option<UtcInstant> moment, UtcInstant now) =>
            moment.TryGet(out UtcInstant then) ? Option.Some(Between(then, now)) : Option.None<Duration>();

        /// <summary>The time from the one moment to the other, none when the clock was put back between them.</summary>
        private static Duration Between(UtcInstant then, UtcInstant now) => new(Math.Max(0L, now.UnixSeconds - then.UnixSeconds));

        private void Keep(AdBook book)
        {
            _book = book;
            _books.Write(book);
        }
    }
}
