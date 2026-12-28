namespace CoveredLot.Core.Ads
{
    /// <summary>What Google's ad library says to the game (<see cref="IGoogleAds"/>). Closed set.</summary>
    public abstract class GoogleAdsAnswer
    {
        private GoogleAdsAnswer()
        {
        }

        /// <summary>What there is of the player's consent: at the question of a start, and after each form.</summary>
        public sealed class Consent : GoogleAdsAnswer
        {
            internal Consent(bool isAnswered, bool formIsDue, bool hasOptions, bool mayLoad)
            {
                IsAnswered = isAnswered;
                FormIsDue = formIsDue;
                HasOptions = hasOptions;
                MayLoad = mayLoad;
            }

            /// <summary>Whether Google's servers answered. While they do not, the rest is as at the player's last start.</summary>
            public bool IsAnswered { get; }

            /// <summary>Whether Google's form must be shown, and is ready to.</summary>
            public bool FormIsDue { get; }

            /// <summary>Whether the player must be offered the way back to their answer.</summary>
            public bool HasOptions { get; }

            /// <summary>Whether ads may be loaded.</summary>
            public bool MayLoad { get; }
        }

        /// <summary>An ad of this kind is loaded, and waits.</summary>
        public sealed class Loaded : GoogleAdsAnswer
        {
            internal Loaded(AdKind kind) => Kind = kind;

            public AdKind Kind { get; }
        }

        /// <summary>There is no ad of this kind now: Google had none, or could not be reached.</summary>
        public sealed class NoneLoaded : GoogleAdsAnswer
        {
            internal NoneLoaded(AdKind kind) => Kind = kind;

            public AdKind Kind { get; }
        }

        /// <summary>The ad covers the game.</summary>
        public sealed class Opened : GoogleAdsAnswer
        {
            internal Opened()
            {
            }
        }

        /// <summary>The player has watched the ad for as long as its reward asks. It still covers the game.</summary>
        public sealed class Earned : GoogleAdsAnswer
        {
            internal Earned()
            {
            }
        }

        /// <summary>The game shows again: the ad is closed, or did not open.</summary>
        public sealed class Closed : GoogleAdsAnswer
        {
            internal Closed()
            {
            }
        }
    }
}
