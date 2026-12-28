using CoveredLot.Core.Accounts;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The foot of the settings (Q234; docs/design-q198/pick/settings.html): under what is switched, what opens something, each
    /// under its heading, and a last line with the game's version and the code of the player's account online (Q115). The first
    /// is the languages, once the game speaks more than one (<see cref="LanguagesPicture"/>).
    /// </summary>
    public sealed class SettingsFootPicture
    {
        private SettingsFootPicture(string version, Option<string> code, Option<LanguagesPicture> languages, bool hasAdOptions)
        {
            Version = version;
            Code = code;
            Languages = languages;
            HasAdOptions = hasAdOptions;
        }

        /// <summary>The languages, whose heading and spoken one stand on the way to their page; None while the game speaks one alone.</summary>
        public Option<LanguagesPicture> Languages { get; }

        /// <summary>"PRIVACY", over the ways to the ad network's options and to the privacy policy.</summary>
        public string PrivacyHead { get; } = Copy.PrivacyHead;

        /// <summary>"PRIVACY OPTIONS", on a plate that is there only while there are some (<see cref="HasAdOptions"/>).</summary>
        public string OptionsPlate { get; } = Copy.PrivacyOptions;

        /// <summary>Whether the player has answered a form of the ad network's, and so may change the answer (K24).</summary>
        public bool HasAdOptions { get; }

        /// <summary>"PRIVACY POLICY"</summary>
        public string PolicyPlate { get; } = Copy.Caps(Copy.PrivacyPolicy);

        /// <summary>"YOUR ONLINE DATA", over the plate that has it deleted; both are there only while there is a <see cref="Code"/>.</summary>
        public string OnlineDataHead { get; } = Copy.OnlineDataHead;

        /// <summary>"DELETE IT"</summary>
        public string DeletePlate { get; } = Copy.DeleteIt;

        /// <summary>"ABOUT", over the ways to the rules and to the credits.</summary>
        public string AboutHead { get; } = Copy.AboutHead;

        /// <summary>"HELP"</summary>
        public string HelpPlate { get; } = Copy.HelpPlate;

        /// <summary>"CREDITS"</summary>
        public string CreditsPlate { get; } = Copy.CreditsHead;

        /// <summary>"VERSION 1.0.0"</summary>
        public string Version { get; }

        /// <summary>"PLAYER CODE", before the code.</summary>
        public string CodeHead { get; } = Copy.PlayerCodeHead;

        /// <summary>The account's code, "WFGVJ-QQCMP"; None while the servers hold nothing of the player.</summary>
        public Option<string> Code { get; }

        /// <param name="version">The game's version, as the build has it.</param>
        /// <param name="account">The code of the player's account online, if they have one.</param>
        /// <param name="languages">The languages the game speaks, if there is more than one.</param>
        /// <param name="hasAdOptions">Whether the ad network has a form for the player to open anew.</param>
        public static SettingsFootPicture Of(string version, Option<PlayerCode> account, Option<LanguagesPicture> languages, bool hasAdOptions) =>
            new(Copy.VersionLine(version), account.TryGet(out PlayerCode? code) ? Option.Some(code.Shown) : Option.None<string>(), languages, hasAdOptions);
    }
}
