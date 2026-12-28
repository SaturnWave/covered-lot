using System;
using System.Xml.Linq;
using CoveredLot.Core.Ads;
using UnityEditor.Android;
using UnityEngine;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Names the game to Google's ads in the manifest of a build that holds them (P15 item 5): as Android starts the game,
    /// Google's library reads the app's id at AdMob there, and stops the game when there is none, or one out of form. The id is
    /// that of <see cref="GoogleAdIds"/>: the game's own in a release build that was given it, and else Google's for tests.
    /// </summary>
    public sealed class GoogleAdsManifest : IPostGenerateGradleAndroidProject
    {
        private const string AppId = "com.google.android.gms.ads.APPLICATION_ID";

        public int callbackOrder => 0;

        /// <summary>Unity has written the Gradle project, the unity library at <paramref name="path"/>.</summary>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (!GooglePartsInBuild.Held.HasFlag(GoogleParts.Ads))
            {
                return;
            }

            GoogleAdIds ids = GoogleAdIds.OfThisBuild;
            UnityLibraryManifest.Change(path, manifest => NameTheApp(manifest, ids.App));
            Debug.Log("GoogleAdsManifest: the build's manifest names the app to Google's ads by " + (ids.AreForTests ? "Google's id for tests." : "the game's own id."));
        }

        /// <summary>Puts the app's id into the manifest, where Google's library reads it.</summary>
        public static void NameTheApp(XElement manifest, string app)
        {
            XElement application = manifest.Element("application") ?? throw new InvalidOperationException("GoogleAdsManifest: the unity library's manifest holds no application.");
            application.Add(new XElement(
                "meta-data", new XAttribute(UnityLibraryManifest.Android + "name", AppId), new XAttribute(UnityLibraryManifest.Android + "value", app)));
        }
    }
}
