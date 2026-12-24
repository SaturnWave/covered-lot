using CoveredLot.Core.Languages;
using PuzzleCore;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace CoveredLot.Client
{
    /// <summary>The language the phone is set to, as Android tells the game: the phone's own, or the one its player has set for this game alone.</summary>
    internal static class PhoneLanguage
    {
        /// <summary>The game's language for it; None where the game has none, and English in the editor.</summary>
        public static Option<Language> Now()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var locales = new AndroidJavaClass("java.util.Locale");
            using AndroidJavaObject locale = locales.CallStatic<AndroidJavaObject>("getDefault");
            return LanguageRules.ForAPhoneSetTo(locale.Call<string>("toLanguageTag"));
#else
            return Option.Some(Language.English);
#endif
        }
    }
}
