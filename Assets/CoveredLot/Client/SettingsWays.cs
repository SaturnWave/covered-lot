using System;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>What the settings' plates open.</summary>
    public sealed class SettingsWays
    {
        /// <param name="stats">Opens the player's stats.</param>
        /// <param name="languages">Opens the languages, once the game speaks more than one.</param>
        /// <param name="help">Opens the rules.</param>
        /// <param name="credits">Opens the credits.</param>
        /// <param name="adOptions">Opens the ad network's form anew, once it has one for the player.</param>
        /// <param name="testData">Opens Test data; None without play data, and the settings have no plate for it.</param>
        /// <param name="privacyPolicy">Opens the privacy policy; None while it has no address, and no plate.</param>
        /// <remarks>Every call names the ways, as steps side by side would swap unseen.</remarks>
        public SettingsWays(Action stats, Action languages, Action help, Action credits, Action adOptions, Option<Action> testData, Option<Action> privacyPolicy)
        {
            Stats = stats;
            Languages = languages;
            Help = help;
            Credits = credits;
            AdOptions = adOptions;
            TestData = testData;
            PrivacyPolicy = privacyPolicy;
        }

        public Action Stats { get; }

        public Action Languages { get; }

        public Action Help { get; }

        public Action Credits { get; }

        public Action AdOptions { get; }

        public Option<Action> TestData { get; }

        public Option<Action> PrivacyPolicy { get; }
    }
}
