using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Accounts;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Makes an APK of the enabled scenes in the build (Main only, which ProjectSetup sets) at the path the CLI forwards as
    /// <c>-buildOutput</c>, signed with the debug keystore, in strict mode: without it a build that reports errors (a shader
    /// that fails to compile, a missing script) can still end as Succeeded. With <c>-ads yes</c> it holds Google's ads
    /// (<see cref="GooglePartsInBuild"/>), by Google's ids for tests, which no APK has others than, and with
    /// <c>-playGames yes</c> Google Play Games, by the game's own ids, as Google has none for tests there. It never holds
    /// Google Play's billing, which sells only in the store's own version.
    /// </summary>
    internal static class ApkBuild
    {
        private const string BuildOutputArgument = "-buildOutput";
        private const string AdsArgument = "-ads";
        private const string PlayGamesArgument = "-playGames";

        /// <summary>Makes the APK and logs its summary. Returns why there is none; null when there is.</summary>
        /// <param name="builder">The build that is made, as the log names it.</param>
        /// <param name="options">What the build has beside the strict mode.</param>
        public static string? Make(string builder, BuildOptions options)
        {
            string? path = ArgumentOf(BuildOutputArgument);
            if (path == null)
            {
                return "no " + BuildOutputArgument + " path was given; run tools/build-android.sh";
            }

            string[] scenes = EditorBuildSettings.globalScenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
            {
                return "the build holds no enabled scene; run ProjectSetup.Apply";
            }

            GoogleParts parts = PartOf(AdsArgument, GoogleParts.Ads) | PartOf(PlayGamesArgument, GoogleParts.PlayGames);
            if (parts.HasFlag(GoogleParts.PlayGames) && PlayGamesIds.OfThisBuild is null)
            {
                return "an APK with Google Play Games needs the game's ids there; tools/build-android.sh takes them from the blanks file it is given with --blanks";
            }

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            var player = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options | BuildOptions.StrictMode,
            };
            BuildReport report = GooglePartsInBuild.Make(player, parts);

            Debug.Log(builder + ": " + SummaryLine(report.summary) + ", of Google's: " + parts);
            return report.summary.result == BuildResult.Succeeded ? null : "the build did not succeed";
        }

        /// <summary>Logs why there is no APK, if there is none, and ends the editor with exit code 1, which the CLI returns.</summary>
        public static void EndTheEditorUnlessBuilt(string builder, string? problem)
        {
            if (problem != null)
            {
                Debug.LogError(builder + ": " + problem + ".");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>The part when the argument says yes to it, and else none.</summary>
        private static GoogleParts PartOf(string argument, GoogleParts part) => ArgumentOf(argument) == "yes" ? part : GoogleParts.None;

        /// <summary>The value that follows the argument on the editor's command line; null when the argument is missing or is the last one.</summary>
        public static string? ArgumentOf(string name)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, name);
            return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
        }

        /// <summary>The result, the error and warning counts, the size in bytes and the output path.</summary>
        private static string SummaryLine(BuildSummary summary) =>
            summary.result.ToString() + ", "
            + summary.totalErrors.ToString(CultureInfo.InvariantCulture) + " errors, "
            + summary.totalWarnings.ToString(CultureInfo.InvariantCulture) + " warnings, "
            + summary.totalSize.ToString(CultureInfo.InvariantCulture) + " bytes, " + summary.outputPath;
    }
}
