using System;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// The game's ads as Google's library has them (P15 item 5), over the phone's piece that speaks with it
    /// (<see cref="IGoogleAds"/>).
    /// <list type="bullet">
    /// <item><description>No ad is loaded before Google's servers have said what the player must be asked, nor while a form
    /// waits for the player's answer (K24). What the game wanted until then is loaded once it may be.</description></item>
    /// <item><description>One ad of each kind is loaded ahead, when the game asks for one. An ad that has waited for the
    /// better part of an hour counts as none: Google takes back what is older. A question that brought none, or stays open, is
    /// asked again a minute later at the earliest.</description></item>
    /// <item><description>As the player opens the form to change their answer, the ads that wait count as none, since they
    /// were loaded under the old one.</description></item>
    /// </list>
    /// </summary>
    public sealed class GoogleAds : IAdsBetweenLevels, IRewardedAds, IAdConsent
    {
        /// <summary>How long a loaded ad may wait, in seconds: a little less than the hour that Google gives it.</summary>
        public const int SecondsAnAdWaits = 55 * 60;

        /// <summary>The time from one question for an ad to the next one, in seconds, while none has come.</summary>
        public const int SecondsBetweenQuestions = 60;

        private readonly IGoogleAds _google;
        private readonly Func<UtcInstant> _now;
        private readonly Supply _betweenLevels = new(AdKind.BetweenLevels);
        private readonly Supply _rewarded = new(AdKind.Rewarded);

        private Option<ShownAd> _shown;
        private bool _hasAskedForConsent;
        private bool _mayLoad;

        /// <param name="google">The phone's piece, which from now on answers these ads.</param>
        /// <param name="now">The phone's clock.</param>
        public GoogleAds(IGoogleAds google, Func<UtcInstant> now)
        {
            _google = google;
            _now = now;
            google.Says = Hear;
        }

        public bool FormIsDue { get; private set; }

        public bool HasOptions { get; private set; }

        bool IAdsBetweenLevels.IsLoaded => IsLoaded(_betweenLevels);

        bool IRewardedAds.IsLoaded => IsLoaded(_rewarded);

        public void Begin()
        {
            if (!_hasAskedForConsent)
            {
                _hasAskedForConsent = true;
                _google.AskForConsent();
            }
        }

        public void ShowForm()
        {
            FormIsDue = false;
            _google.ShowForm();
        }

        public void ShowOptions()
        {
            _mayLoad = false;
            _betweenLevels.LetGo();
            _rewarded.LetGo();
            _google.ShowOptions();
        }

        void IAdsBetweenLevels.LoadOne() => LoadOne(_betweenLevels);

        void IRewardedAds.LoadOne() => LoadOne(_rewarded);

        void IAdsBetweenLevels.Show(Action opened, Action closed) => Show(_betweenLevels, opened, _ => closed());

        void IRewardedAds.Show(Action<RewardedAdEnd> ended) => Show(_rewarded, () => { }, ended);

        private void LoadOne(Supply supply)
        {
            supply.IsWanted = !_mayLoad;
            if (_mayLoad && !IsLoaded(supply) && !IsWithin(supply.AskedAt, SecondsBetweenQuestions))
            {
                supply.LoadedAt = Option.None<UtcInstant>();
                supply.AskedAt = Option.Some(_now());
                _google.Load(supply.Kind);
            }
        }

        private void Show(Supply supply, Action opened, Action<RewardedAdEnd> ended)
        {
            if (!IsLoaded(supply))
            {
                ended(RewardedAdEnd.NotEarned);
                return;
            }

            supply.LoadedAt = Option.None<UtcInstant>();
            _shown = Option.Some(new ShownAd(opened, ended));
            _google.Show(supply.Kind);
        }

        private bool IsLoaded(Supply supply) => IsWithin(supply.LoadedAt, SecondsAnAdWaits);

        /// <summary>Whether the moment lies less than this many seconds back. By a clock put back since then it does not.</summary>
        private bool IsWithin(Option<UtcInstant> moment, int seconds)
        {
            if (!moment.TryGet(out UtcInstant then))
            {
                return false;
            }

            long passed = _now().UnixSeconds - then.UnixSeconds;
            return passed >= 0 && passed < seconds;
        }

        private void Hear(GoogleAdsAnswer answer)
        {
            switch (answer)
            {
                case GoogleAdsAnswer.Consent consent:
                    HearOfConsent(consent);
                    break;
                case GoogleAdsAnswer.Loaded loaded:
                    HearOfALoadedOne(SupplyOf(loaded.Kind));
                    break;
                case GoogleAdsAnswer.NoneLoaded:
                    // The next question comes a minute after the one that brought none (LoadOne).
                    break;
                case GoogleAdsAnswer.Opened when _shown.TryGet(out ShownAd? opened):
                    opened.Opened();
                    break;
                case GoogleAdsAnswer.Earned when _shown.TryGet(out ShownAd? earned):
                    earned.End = RewardedAdEnd.Earned;
                    break;
                case GoogleAdsAnswer.Closed when _shown.TryGet(out ShownAd? closed):
                    _shown = Option.None<ShownAd>();
                    closed.Ended(closed.End);
                    break;
                default:
                    // A word about an ad while the game shows none of Google's concerns nobody.
                    break;
            }
        }

        private void HearOfConsent(GoogleAdsAnswer.Consent consent)
        {
            FormIsDue = consent.FormIsDue;
            HasOptions = consent.HasOptions;
            _mayLoad = consent.MayLoad;
            _hasAskedForConsent = consent.IsAnswered;
            foreach (Supply supply in new[] { _betweenLevels, _rewarded })
            {
                if (supply.IsWanted)
                {
                    LoadOne(supply);
                }
            }
        }

        /// <summary>An ad has come. One that was asked for before the player opened the options is let go of.</summary>
        private void HearOfALoadedOne(Supply supply)
        {
            if (supply.AskedAt.HasValue)
            {
                supply.AskedAt = Option.None<UtcInstant>();
                supply.LoadedAt = Option.Some(_now());
            }
        }

        private Supply SupplyOf(AdKind kind) => kind == AdKind.Rewarded ? _rewarded : _betweenLevels;

        /// <summary>What there is of the ads of one kind.</summary>
        private sealed class Supply
        {
            public Supply(AdKind kind) => Kind = kind;

            public AdKind Kind { get; }

            /// <summary>Whether the game wants an ad that may not be loaded yet.</summary>
            public bool IsWanted { get; set; }

            /// <summary>When Google was last asked for an ad; None once one has come of it.</summary>
            public Option<UtcInstant> AskedAt { get; set; }

            /// <summary>When the ad that waits was loaded; None while none does.</summary>
            public Option<UtcInstant> LoadedAt { get; set; }

            /// <summary>Lets go of the ad that waits or is on its way, and wants another in its place.</summary>
            public void LetGo()
            {
                IsWanted |= AskedAt.HasValue || LoadedAt.HasValue;
                AskedAt = Option.None<UtcInstant>();
                LoadedAt = Option.None<UtcInstant>();
            }
        }

        /// <summary>The ad on screen, and whom to tell of it.</summary>
        private sealed class ShownAd
        {
            public ShownAd(Action opened, Action<RewardedAdEnd> ended)
            {
                Opened = opened;
                Ended = ended;
            }

            public Action Opened { get; }

            public Action<RewardedAdEnd> Ended { get; }

            /// <summary>How it ends once it is closed.</summary>
            public RewardedAdEnd End { get; set; } = RewardedAdEnd.NotEarned;
        }
    }
}
