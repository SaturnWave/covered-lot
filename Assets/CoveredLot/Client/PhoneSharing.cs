using CoveredLot.Client.Paper;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine.Android;
#else
using System.IO;
#endif

namespace CoveredLot.Client
{
    /// <summary>
    /// The phone's own clipboard and its sheet for sharing. The editor has no such sheet: a text shared there is copied, and
    /// a picture is kept as a file that the console names.
    /// </summary>
    internal sealed class PhoneSharing : IPhoneSharing
    {
        private readonly CardPrinter _printer;

        public PhoneSharing(CardPrinter printer) => _printer = printer;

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

        public void Share(string title, SharedDayCard card) => _printer.Print(card, picture => Send(title, picture));

        /// <summary>Hands the picture to the sheet, through the class that lends Android's other apps its file (Plugins/Android/SharedPicture.java).</summary>
        private static void Send(string title, byte[] picture)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Java's bytes are signed; Unity passes no array of the others.
            var bytes = new sbyte[picture.Length];
            Buffer.BlockCopy(picture, 0, bytes, 0, picture.Length);
            using var sender = new AndroidJavaClass("com.saturnwave.deduce.SharedPicture");
            sender.CallStatic("send", AndroidApplication.currentActivity, title, bytes);
#else
            string path = Path.Combine(Application.temporaryCachePath, "covered-lot-shared-picture.png");
            File.WriteAllBytes(path, picture);
            Debug.Log("The picture for the sheet \"" + title + "\" is kept in " + path);
#endif
        }
    }
}
