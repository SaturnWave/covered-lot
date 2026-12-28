using System;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Development;

namespace CoveredLot.Client
{
    /// <summary>
    /// The ads of one network, as the game takes them (P15 item 5): those that come by themselves between two levels, those that
    /// the player chooses to watch, and what the network must ask the player.
    /// </summary>
    internal sealed class AdNetwork
    {
        private AdNetwork(IAdsBetweenLevels betweenLevels, IRewardedAds rewarded, IAdConsent consent)
        {
            BetweenLevels = betweenLevels;
            Rewarded = rewarded;
            Consent = consent;
        }

        public IAdsBetweenLevels BetweenLevels { get; }

        public IRewardedAds Rewarded { get; }

        public IAdConsent Consent { get; }

        /// <summary>No network's: ads that only say that one would play, and ask nobody for anything.</summary>
        public static AdNetwork Of(TestAds ads) => new(ads, ads, new NoAdConsent());

        /// <summary>Google's, in a build that holds the piece that speaks with it (<see cref="PhoneGoogleAds.IsInThisBuild"/>).</summary>
        /// <param name="isSilent">Whether the player has switched the game's sounds off.</param>
        public static AdNetwork OfGoogle(Func<bool> isSilent)
        {
            var ads = new GoogleAds(new PhoneGoogleAds(GoogleAdIds.OfThisBuild, isSilent), PhoneClock.Now);
            return new(ads, ads, ads);
        }
    }
}
