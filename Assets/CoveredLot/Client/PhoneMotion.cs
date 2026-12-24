using CoveredLot.Core.Settings;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Android;
using Motion = CoveredLot.Core.Settings.Motion;
#endif

namespace CoveredLot.Client
{
    /// <summary>
    /// The motion the phone is set to. Android's Remove animations, among its accessibility settings, sets the length of
    /// every app's animations to nothing, and leaves it to a game that draws its own to follow. The game reads that length
    /// and not ValueAnimator.areAnimatorsEnabled, which the battery saver can turn off too.
    /// </summary>
    internal static class PhoneMotion
    {
        /// <summary>The motion as the phone is set now: reduced where its animations are removed, and full in the editor.</summary>
        public static Motion Now()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using AndroidJavaObject resolver = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getContentResolver");
            using var settings = new AndroidJavaClass("android.provider.Settings$Global");
            return settings.CallStatic<float>("getFloat", resolver, "animator_duration_scale", 1f) > 0f ? Motion.Full : Motion.Reduced;
#else
            return Motion.Full;
#endif
        }
    }
}
