using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// The Android release build (P12 item 9; Q85, Q89): an App Bundle for Google Play's internal testing track, of
    /// package com.saturnwave.deduce, in strict mode and without the development player, signed with the debug key. Its
    /// manifest asks for no INTERNET permission (<see cref="ReleaseManifest"/>, Q200), and it holds the native libraries'
    /// symbol table for Play alone, from which Android vitals names the functions of a native crash or ANR.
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
            switch (ReleaseRequest.Of(Environment.GetCommandLineArgs(), Copy.UnfilledBlanks))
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
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = request.Output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.StrictMode,
                });
            }
            finally
            {
                ReleaseManifest.ForRelease = false;
                kept.PutBack();
                AssetDatabase.SaveAssets();
            }

            Debug.Log("ReleaseBuild: " + SummaryLine(report.summary) + ", version " + request.VersionName + " ("
                + request.VersionCode.ToString(CultureInfo.InvariantCulture) + "), signed with the debug key until the script signs it");
            if (report.summary.result != BuildResult.Succeeded)
            {
                ExitWithFailure("the build did not succeed");
            }
        }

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

        /// <summary>The development build's settings that the release build changes for its run, and puts back after it.</summary>
        private sealed class DevelopmentSettings
        {
            private string _applicationId = string.Empty;
            private string _versionName = string.Empty;
            private int _versionCode;
            private bool _appBundle;
            private bool _androidProject;
            private Unity.Android.Types.DebugSymbolLevel _symbolLevel;
            private Unity.Android.Types.DebugSymbolFormat _symbolFormat;

            public static DevelopmentSettings Take() => new DevelopmentSettings
            {
                _applicationId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                _versionName = PlayerSettings.bundleVersion,
                _versionCode = PlayerSettings.Android.bundleVersionCode,
                _appBundle = EditorUserBuildSettings.buildAppBundle,
                _androidProject = EditorUserBuildSettings.exportAsGoogleAndroidProject,
                _symbolLevel = UnityEditor.Android.UserBuildSettings.DebugSymbols.level,
                _symbolFormat = UnityEditor.Android.UserBuildSettings.DebugSymbols.format,
            };

            public void PutBack()
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, _applicationId);
                PlayerSettings.bundleVersion = _versionName;
                PlayerSettings.Android.bundleVersionCode = _versionCode;
                EditorUserBuildSettings.buildAppBundle = _appBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = _androidProject;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = _symbolLevel;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format = _symbolFormat;
            }
        }
    }
}
