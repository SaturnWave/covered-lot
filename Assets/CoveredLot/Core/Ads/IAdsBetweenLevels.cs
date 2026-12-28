using System;

namespace CoveredLot.Core.Ads
{
    /// <summary>The ads that come between two levels, as the game asks the ad network for them (P15 item 5): one at a time, over the whole screen.</summary>
    public interface IAdsBetweenLevels
    {
        /// <summary>Whether an ad is loaded, so that it can show at once.</summary>
        bool IsLoaded { get; }

        /// <summary>An ad may come before long: one is loaded, unless one waits or is on its way.</summary>
        void LoadOne();

        /// <summary>Shows the loaded ad. What it tells, it tells on the game's thread.</summary>
        /// <param name="opened">Told once the ad covers the game; never, when it did not open.</param>
        /// <param name="closed">Told once the game shows again, also when the ad did not open. The game waits for it.</param>
        void Show(Action opened, Action closed);
    }
}
