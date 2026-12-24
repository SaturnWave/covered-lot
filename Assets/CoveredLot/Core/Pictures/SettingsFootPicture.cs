using CoveredLot.Core.Accounts;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The foot of the settings (Q234; docs/design-q198/pick/settings.html): under what is switched, what opens something, each
    /// under its heading, and a last line with the game's version and the code of the player's account online (Q115).
    /// </summary>
    public sealed class SettingsFootPicture
    {
        private SettingsFootPicture(string version, Option<string> code)
        {
            Version = version;
            Code = code;
        }

        /// <summary>"PRIVACY", over the way to the privacy policy.</summary>
        public string PrivacyHead { get; } = Copy.PrivacyHead;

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
        public static SettingsFootPicture Of(string version, Option<PlayerCode> account) =>
            new(Copy.VersionLine(version), account.TryGet(out PlayerCode? code) ? Option.Some(code.Shown) : Option.None<string>());
    }
}
