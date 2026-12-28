using PuzzleCore;

namespace CoveredLot.Core
{
    /// <summary>
    /// The words of what the settings lead to at their foot (Q234; docs/design-q198/pick/settings.html): the languages, the
    /// privacy policy, the player's online data (Q115) with the slips of its deletion, help and the credits, and the last line's
    /// version and code.
    /// </summary>
    public static partial class Copy
    {
        /// <summary>Over the languages the game speaks, and over the settings' way to them.</summary>
        internal static string LanguageHead => Say("LANGUAGE");

        internal static string PrivacyHead => Say("PRIVACY");

        /// <summary>On the plate that opens the ad network's form anew (K24).</summary>
        internal static string PrivacyOptions => Say("PRIVACY OPTIONS");

        internal static string OnlineDataHead => Say("YOUR ONLINE DATA");

        internal static string AboutHead => Say("ABOUT");

        internal static string HelpPlate => Say("HELP");

        internal static string CreditsHead => Say("CREDITS");

        /// <summary>Before the code by which the game's maker finds the player's online data.</summary>
        internal static string PlayerCodeHead => Say("PLAYER CODE");

        internal static string DeleteIt => Say("DELETE IT");

        internal static string KeepIt => Say("KEEP IT");

        internal static string OkWord => Say("OK");

        internal static ReadOnlyArray<string> DeleteForGoodLines => SayLines("Delete it\nfor good?");

        /// <summary>Under what the servers hold of the player.</summary>
        internal static string OnlineDataGoes => Say("Your league, duels and daily results go.");

        /// <summary>Under what they do not hold.</summary>
        internal static string PhoneKeeps => Say("Your levels and gold stay on this phone.");

        internal static string ItIsDeleted => Say("It is deleted.");

        internal static ReadOnlyArray<string> StartsNewLines => SayLines("The league and the duels start new\nif you play them again.");

        internal static string NotDeletedYet => Say("Not deleted yet.");

        internal static string ServerDidNotAnswer => Say("The server did not answer.");

        internal static string TryAgainOnline => Say("Try again when you are online.");

        /// <summary>The game's version, as the build has it: "VERSION 1.0.0".</summary>
        internal static string VersionLine(string version) => Filled(VersionOfTheGame, version);

        private static string VersionOfTheGame => Say("VERSION {0}");
    }
}
