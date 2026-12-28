using System;
using CoveredLot.Core.Ads;

namespace CoveredLot.Core.Development
{
    /// <summary>Rewarded ads that are over as they begin, watched to their reward: what the tests and the captures play with where the ad itself is not their matter.</summary>
    public sealed class AdsWatchedAtOnce : IRewardedAds
    {
        public bool IsLoaded => true;

        public void LoadOne()
        {
        }

        public void Show(Action<RewardedAdEnd> ended) => ended(RewardedAdEnd.Earned);
    }
}
