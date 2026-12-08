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
    /// The development run a launch names (<see cref="DevRuns"/>), and the bot run's settings line: on Android the launch
    /// intent's extras under <see cref="DevRuns.Key"/> and <see cref="DevRuns.BotKey"/>, which adb's "-e covered-lot-run
    /// par-paths" sets; elsewhere the command line, which Core reads.
    /// </summary>
    internal static class LaunchRequest
    {
        /// <summary>The run the launch names; None when it names no run, or one Core does not know.</summary>
        public static Option<DevRun> RequestedRun() =>
            Given(DevRuns.Key).TryGet(out string? name) ? DevRuns.Named(name) : Option.None<DevRun>();

        /// <summary>The bot run's settings line the launch gives; None when it gives none.</summary>
        public static Option<string> RequestedBotSettings() => Given(DevRuns.BotKey);

        /// <summary>What the launch gives under the key: the intent's extra on Android, elsewhere the command line's argument after it.</summary>
        private static Option<string> Given(string key)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // The activity is Unity's own instance, kept for the app's life: only the intent this call makes is disposed.
            using AndroidJavaObject intent = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getIntent");
            string? value = intent.Call<string>("getStringExtra", key);
            return value is null ? Option.None<string>() : Option.Some(value);
#else
            return DevRuns.ArgumentAfter(Environment.GetCommandLineArgs(), key);
#endif
        }
    }
}
