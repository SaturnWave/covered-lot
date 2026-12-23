using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace CoveredLot.Client
{
    /// <summary>The phone's own clipboard and its sheet for sharing. The editor has no such sheet, so what is shared there is copied.</summary>
    internal sealed class PhoneSharing : IPhoneSharing
    {
        public string Copied => GUIUtility.systemCopyBuffer ?? string.Empty;

        public void Copy(string text) => GUIUtility.systemCopyBuffer = text;

        public void Share(string title, string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android's calls on an intent return the intent itself, each time as a reference of its own to let go of.
            using var message = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
            message.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
            message.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
            using var intents = new AndroidJavaClass("android.content.Intent");
            using AndroidJavaObject sheet = intents.CallStatic<AndroidJavaObject>("createChooser", message, title);

            // The activity is Unity's own instance, kept for the app's life: only the intents this call makes are disposed.
            AndroidApplication.currentActivity.Call("startActivity", sheet);
#else
            Copy(text);
#endif
        }
    }
}
