using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Makes a build with those of Google's parts that it is asked to hold, and keeps the others out of it. A part is an Android
    /// library of the game's own that speaks with one of Google's, which Gradle brings along with its permissions, to sell, to
    /// tell the phone's advertising id and to reach the network. No other build may ask for them (tools/check-permissions.sh).
    /// Google Play Games asks for none, but its library would start with the app (tools/check-play-games.sh).
    /// </summary>
    public sealed class GooglePartsInBuild : IPreprocessBuildWithReport
    {
        /// <summary>The library that speaks with Google Play, which Unity takes for one plugin.</summary>
        public const string BillingLibrary = "Assets/Plugins/Android/GooglePlayBilling.androidlib";

        /// <summary>The library that speaks with Google for the ads.</summary>
        public const string AdsLibrary = "Assets/Plugins/Android/GoogleAds.androidlib";

        /// <summary>The library that asks Google Play Games who plays.</summary>
        public const string PlayGamesLibrary = "Assets/Plugins/Android/GooglePlayGames.androidlib";

        /// <summary>The library that gives a build with any of the parts what Google's libraries say of the software of others in them (P15 item 10).</summary>
        public const string NoticesLibrary = "Assets/Plugins/Android/GoogleNotices.androidlib";

        /// <summary>The symbol by which the game's code knows that its build holds Google's ads (Client's PhoneGoogleAds).</summary>
        public const string AdsSymbol = "COVEREDLOT_GOOGLE_ADS";

        /// <summary>What the build being made holds: <see cref="Make"/> sets it for its run alone.</summary>
        public static GoogleParts Held { get; set; }

        public int callbackOrder => 0;

        /// <summary>Makes the build of these options with these parts in it.</summary>
        public static BuildReport Make(BuildPlayerOptions options, GoogleParts parts)
        {
            options.extraScriptingDefines = parts.HasFlag(GoogleParts.Ads) ? new[] { AdsSymbol } : Array.Empty<string>();
            try
            {
                Held = parts;
                return BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                Held = GoogleParts.None;
            }
        }

        public void OnPreprocessBuild(BuildReport report) => LeaveOutWhatIsNotHeld();

        /// <summary>Has Unity ask <see cref="Held"/> for each library each time it gathers a build's plugins.</summary>
        public static void LeaveOutWhatIsNotHeld()
        {
            LeaveOutUnless(() => Held.HasFlag(GoogleParts.Billing), BillingLibrary);
            LeaveOutUnless(() => Held.HasFlag(GoogleParts.Ads), AdsLibrary);
            LeaveOutUnless(() => Held.HasFlag(GoogleParts.PlayGames), PlayGamesLibrary);
            LeaveOutUnless(() => Held != GoogleParts.None, NoticesLibrary);
        }

        private static void LeaveOutUnless(Func<bool> isHeld, string path)
        {
            if (!(AssetImporter.GetAtPath(path) is PluginImporter library))
            {
                throw new BuildFailedException("GooglePartsInBuild: Unity does not take " + path + " for a plugin, so nothing would keep it out of a build.");
            }

            library.SetIncludeInBuildDelegate(_ => isHeld());
        }
    }
}
