using PuzzleCore;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// Google Play's licence key of this app, as the Play Console shows it: the public half of the key Google signs the app's
    /// purchases with. This repository holds no key of any kind, so a release build that has Google Play's billing gets it from the
    /// file of the user's details (tools/fill-blanks.sh). Any other build has none, and sells nothing.
    /// </summary>
    public static partial class GooglePlayKey
    {
        /// <summary>This build's; None in a build without Google Play's billing.</summary>
        public static Option<string> OfThisBuild { get; } = Read();

        /// <summary>Whether this build has one, for the editor's build code, which knows none of the engine's types.</summary>
        public static bool IsInThisBuild => OfThisBuild.HasValue;

        private static Option<string> Read()
        {
            string key = string.Empty;
            Fill(key: ref key);
            return key.Length > 0 ? Option.Some(key) : Option.None<string>();
        }

        /// <summary>Puts the key in place, as <see cref="Copy"/>'s does the details of the texts: the same C# file holds both.</summary>
        static partial void Fill(ref string key);
    }
}
