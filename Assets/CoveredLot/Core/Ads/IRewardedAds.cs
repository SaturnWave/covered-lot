using System;

namespace CoveredLot.Core.Ads
{
    /// <summary>The ads that a player chooses to watch for what they bring, as the game asks the ad network for them (P15 item 5): one at a time, over the whole screen.</summary>
    public interface IRewardedAds
    {
        /// <summary>Whether an ad is loaded, so that it can show at once. While none is, the game offers none.</summary>
        bool IsLoaded { get; }

        /// <summary>The game may offer an ad before long: one is loaded, unless one waits or is on its way.</summary>
        void LoadOne();

        /// <summary>Shows the loaded ad.</summary>
        /// <param name="ended">Told once, on the game's thread, when the game shows again, also when the ad did not open. The game waits for it.</param>
        void Show(Action<RewardedAdEnd> ended);
    }
}
