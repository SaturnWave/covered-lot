using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Shop;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// The Android release build (P12 item 9; Q85, Q89): an App Bundle for Google Play's internal testing track, of
    /// package com.saturnwave.deduce, in strict mode and without the development player, signed with the debug key. Its
    /// manifest asks for no INTERNET permission (<see cref="ReleaseManifest"/>, Q200) and has Android back nothing up
    /// (<see cref="BackupInBuild"/>, Q131), and it holds the native libraries' symbol table for Play alone, from which Android
    /// vitals names the functions of a native crash or ANR. When it is asked to, it holds Google Play's billing and Google's
    /// ads too (<see cref="GooglePartsInBuild"/>), which bring INTERNET back, and Google Play Games.
    /// tools/build-release.sh then takes that signature off and signs the bundle with the upload key through jarsigner,
    /// which asks the user for the passwords itself, so no key or password ever reaches the editor, its files or its log.
    /// The project keeps the development build's settings: this build puts the release's package and version in place for
    /// its own run and puts the earlier ones back afterwards, whatever the build's result, and saves them, so
    /// ProjectSettings.asset never keeps the release's (the script also puts the file back if the editor dies mid-build).
    /// It refuses a project whose Android settings are not the release's: IL2CPP, ARM64 alone, API 25 to 36, and the
    /// debug key. The script runs it with <c>unity build --execute-method CoveredLot.EditorTools.ReleaseBuild.Android
    /// --output-path &lt;aab&gt;</c> and passes the version through --args (<see cref="ReleaseRequest"/>). The editor
    /// exits with 1 when the request or the settings are wrong or the build does not succeed.
    /// </summary>
    public static class ReleaseBuild
    {
        /// <summary>The release's package (Q85), which the first upload to Play makes permanent.</summary>
        public const string ApplicationId = "com.saturnwave.deduce";

        /// <summary>The API level Play requires (ProjectSetup sets it, and the release build checks it).</summary>
        private const int TargetApi = 36;

        /// <summary>The lowest API level the greybox runs on (Q90).</summary>
        private const int MinimumApi = 25;

        public static void Android()
        {
            ReleaseRequest.Valid request;
            GoogleParts ready = ReadyForPlay();
            switch (ReleaseRequest.Of(Environment.GetCommandLineArgs(), Copy.UnfilledBlanks, ready))
            {
                case ReleaseRequest.Valid valid:
                    request = valid;
                    break;
                case ReleaseRequest.Problem problem:
                    ExitWithFailure(problem.Reason);
                    return;
                default:
                    ExitWithFailure("the request is of a kind this build does not know");
                    return;
            }

            if (request.Bundle == ReleaseBundle.PipelineCheck && Copy.UnfilledBlanks.Count > 0)
            {
                Debug.LogWarning("ReleaseBuild: a check of the pipeline with text blanks still to be filled (" + string.Join(", ", Copy.UnfilledBlanks)
                    + "), which a bundle for Play refuses.");
            }

            GoogleParts unready = request.Parts & ~ready;
            if (unready.HasFlag(GoogleParts.Billing))
            {
                Debug.LogWarning("ReleaseBuild: a check of the pipeline with Google Play's billing and without its key, so this build sells nothing; a bundle for Play refuses that.");
            }

            if (unready.HasFlag(GoogleParts.Ads))
            {
                Debug.LogWarning("ReleaseBuild: a check of the pipeline with Google's ads and its ids for tests, so this build shows ads that earn nothing; a bundle for Play refuses that.");
            }

            if (unready.HasFlag(GoogleParts.PlayGames))
            {
                Debug.LogWarning("ReleaseBuild: a check of the pipeline with Google Play Games and without the game's ids there, so this build offers no link; a bundle for Play refuses that.");
            }

            string? wrongSetting = WrongAndroidSetting();
            if (wrongSetting != null)
            {
                ExitWithFailure(wrongSetting + "; run ProjectSetup.Apply");
                return;
            }

            string[] scenes = EditorBuildSettings.globalScenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
            {
                ExitWithFailure("the build holds no enabled scene; run ProjectSetup.Apply");
                return;
            }

            DevelopmentSettings kept = DevelopmentSettings.Take();
            BuildReport report;
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
                PlayerSettings.bundleVersion = request.VersionName;
                PlayerSettings.Android.bundleVersionCode = request.VersionCode;
                EditorUserBuildSettings.buildAppBundle = true;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
                ReleaseManifest.ForRelease = true;
                BackupInBuild.KeepsAllOnThePhone = true;
                var player = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = request.Output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.StrictMode,
                };
                report = GooglePartsInBuild.Make(player, request.Parts);
            }
            finally
            {
                BackupInBuild.KeepsAllOnThePhone = false;
                ReleaseManifest.ForRelease = false;
                kept.PutBack();
                AssetDatabase.SaveAssets();
            }

            Debug.Log("ReleaseBuild: " + SummaryLine(report.summary) + ", version " + request.VersionName + " ("
                + request.VersionCode.ToString(CultureInfo.InvariantCulture) + "), of Google's: " + request.Parts
                + ", signed with the debug key until the script signs it");
            if (report.summary.result != BuildResult.Succeeded)
            {
                ExitWithFailure("the build did not succeed");
            }
        }

        /// <summary>
        /// Those of Google's parts for which this build has what the user's accounts at Google give: Google Play's key, the ads' own
        /// ids, and the game's in Google Play Games.
        /// </summary>
        private static GoogleParts ReadyForPlay() =>
            (GooglePlayKey.IsInThisBuild ? GoogleParts.Billing : GoogleParts.None)
            | (GoogleAdIds.OfThisBuild.AreForTests ? GoogleParts.None : GoogleParts.Ads)
            | (PlayGamesIds.OfThisBuild is null ? GoogleParts.None : GoogleParts.PlayGames);

        /// <summary>The first of the project's Android settings that is not the release's; null when all are.</summary>
        private static string? WrongAndroidSetting()
        {
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            {
                return "the Android scripting backend is not IL2CPP";
            }

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            {
                return "the Android architectures are not ARM64 alone";
            }

            if ((int)PlayerSettings.Android.targetSdkVersion != TargetApi || (int)PlayerSettings.Android.minSdkVersion != MinimumApi)
            {
                return "the Android API levels are not 25 to 36";
            }

            return PlayerSettings.Android.useCustomKeystore ? "the project names a keystore; the release build signs after Unity" : null;
        }

        /// <summary>The result, the error and warning counts, the size in bytes and the output path.</summary>
        private static string SummaryLine(BuildSummary summary) =>
            summary.result.ToString() + ", "
            + summary.totalErrors.ToString(CultureInfo.InvariantCulture) + " errors, "
            + summary.totalWarnings.ToString(CultureInfo.InvariantCulture) + " warnings, "
            + summary.totalSize.ToString(CultureInfo.InvariantCulture) + " bytes, " + summary.outputPath;

        /// <summary>Logs the reason and ends the editor with exit code 1, which the CLI returns.</summary>
        private static void ExitWithFailure(string reason)
        {
            Debug.LogError("ReleaseBuild: " + reason + ".");
            EditorApplication.Exit(1);
        }
    }
}
