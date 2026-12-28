using System;
using System.Globalization;
using System.Xml.Linq;
using CoveredLot.Core.Accounts;
using UnityEditor.Android;
using UnityEngine;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Names the game to Google Play Games in the manifest of a build that holds it (P15 item 7, Q114), where Google's library
    /// reads which game it is once the game starts it. A check of the pipeline without the game's ids names none: it offers no
    /// link either (<see cref="PlayGamesIds"/>), so nothing starts the library.
    /// </summary>
    public sealed class PlayGamesManifest : IPostGenerateGradleAndroidProject
    {
        private const string GameId = "com.google.android.gms.games.APP_ID";

        public int callbackOrder => 0;

        /// <summary>Unity has written the Gradle project, the unity library at <paramref name="path"/>.</summary>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (!GooglePartsInBuild.Held.HasFlag(GoogleParts.PlayGames))
            {
                return;
            }

            if (PlayGamesIds.OfThisBuild is PlayGamesIds ids)
            {
                UnityLibraryManifest.Change(path, manifest => NameTheGame(manifest, ids.App));
                Debug.Log("PlayGamesManifest: the build's manifest names the game to Google Play Games.");
            }
            else
            {
                Debug.LogWarning("PlayGamesManifest: a build with Google Play Games and without the game's ids there, so it offers no link.");
            }
        }

        /// <summary>
        /// Puts the game's id into the manifest, where Google's library reads it as a text. One of digits alone is packed as a
        /// number while it is small enough to be one, so the first digit goes in as its escape.
        /// </summary>
        public static void NameTheGame(XElement manifest, string app)
        {
            XElement application = manifest.Element("application") ?? throw new InvalidOperationException("PlayGamesManifest: the unity library's manifest holds no application.");
            string asText = "\\u" + ((int)app[0]).ToString("x4", CultureInfo.InvariantCulture) + app.Substring(1);
            application.Add(new XElement(
                "meta-data", new XAttribute(UnityLibraryManifest.Android + "name", GameId), new XAttribute(UnityLibraryManifest.Android + "value", asText)));
        }
    }
}
