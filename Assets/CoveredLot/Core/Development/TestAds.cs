using System;
using CoveredLot.Core.Ads;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The ads of a development build and of the trial's (U32) until the game has an ad network's (P15 item 5): those between
    /// levels, and those that a player chooses for a reward. One is always loaded, and in its place the game's screens say that
    /// an ad would play (<see cref="Showing"/>) until the player closes it. As with a real one, the reward of a chosen ad is
    /// theirs only once it has played long enough (<see cref="RewardIsDue"/>). A release build never makes them.
    /// </summary>
    public sealed class TestAds : IAdsBetweenLevels, IRewardedAds
    {
        /// <summary>How long a chosen ad plays before its reward is due.</summary>
        public const int SecondsToTheReward = 5;

        private Action<TestAd> _closed = _ => { };

        /// <summary>What to do when an ad shows, when its reward is due, and when it is closed. Nothing by default.</summary>
        public Action Changed { get; set; } = () => { };

        public bool IsLoaded => true;

        /// <summary>The ad that covers the game; None while none does.</summary>
        public Option<TestAd> Showing { get; private set; }

        /// <summary>Whether an ad covers the game.</summary>
        public bool IsShowing => Showing.HasValue;

        /// <summary>One is always loaded.</summary>
        public void LoadOne()
        {
        }

        public void Show(Action opened, Action closed)
        {
            Cover(TestAd.BetweenLevels, _ => closed());
            opened();
            Changed();
        }

        public void Show(Action<RewardedAdEnd> ended)
        {
            Cover(TestAd.BeforeItsReward, ad => ended(ad == TestAd.RewardDue ? RewardedAdEnd.Earned : RewardedAdEnd.NotEarned));
            Changed();
        }

        /// <summary>The ad on screen has played for as long as its reward asks. Of any other ad, and while none shows, it changes nothing.</summary>
        public void RewardIsDue()
        {
            if (Showing == Option.Some(TestAd.BeforeItsReward))
            {
                Showing = Option.Some(TestAd.RewardDue);
                Changed();
            }
        }

        /// <summary>The player closes the ad. While none shows this changes nothing.</summary>
        public void Close()
        {
            if (!Showing.TryGet(out TestAd ad))
            {
                return;
            }

            Showing = Option.None<TestAd>();
            Changed();
            _closed(ad);
        }

        private void Cover(TestAd ad, Action<TestAd> closed)
        {
            _closed = closed;
            Showing = Option.Some(ad);
        }
    }
}
