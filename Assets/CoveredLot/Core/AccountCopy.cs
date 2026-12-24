namespace CoveredLot.Core
{
    /// <summary>
    /// The words of what the settings lead to at their foot (Q234; docs/design-q198/pick/settings.html): the privacy policy, the
    /// player's online data (Q115) with the slips of its deletion, help and the credits, and the last line's version and code.
    /// </summary>
    public static partial class Copy
    {
        internal const string PrivacyHead = "PRIVACY";

        internal const string OnlineDataHead = "YOUR ONLINE DATA";

        internal const string AboutHead = "ABOUT";

        internal const string HelpPlate = "HELP";

        internal const string CreditsHead = "CREDITS";

        /// <summary>Before the code by which the game's maker finds the player's online data.</summary>
        internal const string PlayerCodeHead = "PLAYER CODE";

        internal const string DeleteIt = "DELETE IT";

        internal const string KeepIt = "KEEP IT";

        internal const string OkWord = "OK";

        internal const string DeleteForGoodStart = "Delete it";

        internal const string DeleteForGoodEnd = "for good?";

        /// <summary>Under what the servers hold of the player.</summary>
        internal const string OnlineDataGoes = "Your league, duels and daily results go.";

        /// <summary>Under what they do not hold.</summary>
        internal const string PhoneKeeps = "Your levels and gold stay on this phone.";

        internal const string ItIsDeleted = "It is deleted.";

        internal const string StartsNewStart = "The league and the duels start new";

        internal const string StartsNewEnd = "if you play them again.";

        internal const string NotDeletedYet = "Not deleted yet.";

        internal const string ServerDidNotAnswer = "The server did not answer.";

        internal const string TryAgainOnline = "Try again when you are online.";

        /// <summary>The game's version, as the build has it: "VERSION 1.0.0".</summary>
        internal static string VersionLine(string version) => "VERSION " + version;
    }
}
