using System;
using CoveredLot.Core.Ads;

namespace CoveredLot.Client
{
    /// <summary>
    /// The phone's piece that speaks with Google for the game's ads, as the game calls it (P15 item 5): Java, in a library that
    /// only a build that is asked to hold it has (Plugins/Android/GoogleAds.androidlib).
    /// </summary>
    internal sealed class PhoneGoogleAds : IGoogleAds
    {
        private const string JavaClass = "com.saturnwave.deduce.ads.GoogleAds";

        private readonly JavaPiece<GoogleAdsAnswer> _piece;
        private readonly Func<bool> _isSilent;

        /// <summary>Makes the piece, from the game's thread. Google hears nothing of it before the game asks it for something.</summary>
        /// <param name="ids">What Google knows the game's ads by.</param>
        /// <param name="isSilent">Whether the player has switched the game's sounds off, which its ads then keep to.</param>
        public PhoneGoogleAds(GoogleAdIds ids, Func<bool> isSilent)
        {
            _isSilent = isSilent;
            _piece = new JavaPiece<GoogleAdsAnswer>(
                JavaClass, GoogleAdsAnswerJson.Read, answer => Says(answer), ids.BetweenLevels, ids.Rewarded, ids.AreForTests);
        }

        /// <summary>Whether this build holds the piece. The code that makes a build tells the compiler (EditorTools.GooglePartsInBuild).</summary>
        public static bool IsInThisBuild =>
#if COVEREDLOT_GOOGLE_ADS
            true;
#else
            false;
#endif

        public Action<GoogleAdsAnswer> Says { get; set; } = _ => { };

        public void AskForConsent() => _piece.Call("askForConsent");

        public void ShowForm() => _piece.Call("showForm");

        public void ShowOptions() => _piece.Call("showOptions");

        public void Load(AdKind kind) => _piece.Call("load", GoogleAdsAnswerJson.NameOf(kind), _isSilent());

        public void Show(AdKind kind) => _piece.Call("show", GoogleAdsAnswerJson.NameOf(kind), _isSilent());
    }
}
