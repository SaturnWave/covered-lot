using System;

namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// The phone's piece that speaks with Google's ad library and its library for consent, as the game's ads ask it
    /// (<see cref="GoogleAds"/>). It decides nothing: it does what it is told, and passes on what becomes of it.
    /// </summary>
    public interface IGoogleAds
    {
        /// <summary>What hears all that the piece says, on the game's thread.</summary>
        Action<GoogleAdsAnswer> Says { get; set; }

        /// <summary>Asks Google's servers what this player must be asked. The answer is <see cref="GoogleAdsAnswer.Consent"/>.</summary>
        void AskForConsent();

        /// <summary>Shows Google's form that is due. Once it is closed, or when it did not open, the consent is said anew.</summary>
        void ShowForm();

        /// <summary>Shows Google's form with which the player changes their answer. Once it is closed, or when it did not open, the consent is said anew.</summary>
        void ShowOptions();

        /// <summary>Has Google load an ad of this kind, in place of the one that waits, if one does. The answer says whether there is one.</summary>
        void Load(AdKind kind);

        /// <summary>Shows the ad of this kind that waits. Its last word is <see cref="GoogleAdsAnswer.Closed"/>, also when it did not open.</summary>
        void Show(AdKind kind);
    }
}
