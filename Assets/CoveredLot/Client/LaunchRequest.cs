using System;
using CoveredLot.Core.Development;
using PuzzleCore;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Android;
#endif

namespace CoveredLot.Client
{
    /// <summary>
    /// The development run a launch names (<see cref="DevRuns"/>): on Android the launch intent's extra under
    /// <see cref="DevRuns.Key"/>, which adb's "-e covered-lot-run par-paths" sets; elsewhere the command line, which Core
    /// reads. None when the launch names no run, or one Core does not know.
    /// </summary>
    internal static class LaunchRequest
    {
        public static Option<DevRun> RequestedRun()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // The activity is Unity's own instance, kept for the app's life: only the intent this call makes is disposed.
            using AndroidJavaObject intent = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getIntent");
            string? name = intent.Call<string>("getStringExtra", DevRuns.Key);
            return name is null ? Option.None<DevRun>() : DevRuns.Named(name);
#else
            return DevRuns.OnCommandLine(Environment.GetCommandLineArgs());
#endif
        }
    }
}
