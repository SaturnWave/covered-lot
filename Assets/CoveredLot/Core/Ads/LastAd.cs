using PuzzleClient;
using SharedClient;

namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// The last ad between levels the player saw: when it opened, how many levels they have won since, and how many such ads its
    /// UTC day had brought them with it. Immutable.
    /// </summary>
    public sealed class LastAd
    {
        internal LastAd(UtcInstant openedAt, WonLevelCount levelsWonSince, InterstitialCount thatDay)
        {
            OpenedAt = openedAt;
            LevelsWonSince = levelsWonSince;
            ThatDay = thatDay;
        }

        public UtcInstant OpenedAt { get; }

        public WonLevelCount LevelsWonSince { get; }

        /// <summary>The ads between levels of the day it opened on, itself among them.</summary>
        public InterstitialCount ThatDay { get; }

        internal LastAd WithLevelWon() => new(OpenedAt, new WonLevelCount(LevelsWonSince.Value + 1), ThatDay);
    }
}
