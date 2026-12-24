using PuzzleClient;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// What the phone keeps for the ads between levels: when the game first started on it, the last such ad, and when the player
    /// last watched a rewarded one. Immutable; the desk turns it over (<see cref="AdDesk"/>), and <see cref="AdBookJson"/>
    /// writes it.
    /// </summary>
    public sealed class AdBook
    {
        internal AdBook(UtcInstant firstLaunch, Option<LastAd> last, Option<UtcInstant> lastRewarded)
        {
            FirstLaunch = firstLaunch;
            Last = last;
            LastRewarded = lastRewarded;
        }

        /// <summary>When the game first started on this phone, or first with this book, for one that it kept no book on before.</summary>
        public UtcInstant FirstLaunch { get; }

        /// <summary>The last ad between levels; None before the first.</summary>
        public Option<LastAd> Last { get; }

        /// <summary>When the player last watched a rewarded ad to its end; None before the first.</summary>
        public Option<UtcInstant> LastRewarded { get; }

        /// <summary>The book of a game that starts for the first time.</summary>
        internal static AdBook StartedAt(UtcInstant now) => new(now, Option.None<LastAd>(), Option.None<UtcInstant>());

        /// <summary>The ads between levels this UTC day has brought so far.</summary>
        internal InterstitialCount AdsOn(UtcDay day) => Last.TryGet(out LastAd? last) && last.OpenedAt.Day == day ? last.ThatDay : new InterstitialCount(0);

        /// <summary>The book with one more ad between levels, which opens now.</summary>
        internal AdBook WithAdAt(UtcInstant now) => new(
            FirstLaunch, Option.Some(new LastAd(now, new WonLevelCount(0), new InterstitialCount(AdsOn(now.Day).Value + 1))), LastRewarded);

        /// <summary>The book with one more level won since the last ad; the same book before the first, from which none are counted.</summary>
        internal AdBook WithLevelWon() => Last.TryGet(out LastAd? last) ? new(FirstLaunch, Option.Some(last.WithLevelWon()), LastRewarded) : this;

        internal AdBook WithRewardedAdAt(UtcInstant now) => new(FirstLaunch, Last, Option.Some(now));
    }
}
