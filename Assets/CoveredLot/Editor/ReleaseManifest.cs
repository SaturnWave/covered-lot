using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEngine;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Takes Android's INTERNET permission out of the release build's manifest (the closed test, Q200). The pages that ask
    /// the game's module on Unity Cloud, the Daily Lot's, the league's and the duels', are the owner's and the trial's
    /// (U32), and a release build has none of them (<see cref="CoveredLot.Client.StoreStart"/>), so it opens no connection;
    /// without the permission Android lets it open none, so the build sends nothing anywhere, as its store listing and
    /// privacy policy say. The change that opens those pages to every player takes this away, and
    /// <see cref="BackupInBuild"/>'s choice with it, once the policy and Play's Data safety form say what the game sends. The
    /// development and the trial build keep the permission, for those pages.
    /// ReleaseBuild turns this on for its own build alone; tools/build-release.sh reads the bundle's permissions
    /// (tools/check-permissions.sh).
    /// </summary>
    internal sealed class ReleaseManifest : IPostGenerateGradleAndroidProject
    {
        private const string Internet = "android.permission.INTERNET";

        /// <summary>Whether the build being made is the release build: ReleaseBuild sets it for its run alone.</summary>
        internal static bool ForRelease { get; set; }

        public int callbackOrder => 0;

        /// <summary>
        /// Unity has written the Gradle project, the unity library at <paramref name="path"/>, whose manifest holds the
        /// permissions Unity adds; for the release build every INTERNET permission goes from it, before Gradle merges it.
        /// </summary>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (!ForRelease)
            {
                return;
            }

            int takenOut = 0;
            UnityLibraryManifest.Change(path, manifest => takenOut = TakeOutInternet(manifest));
            Debug.Log("ReleaseManifest: the release build's manifest asks for no INTERNET permission (" + takenOut.ToString(CultureInfo.InvariantCulture) + " taken out).");
        }

        private static int TakeOutInternet(XElement manifest)
        {
            List<XElement> internet = manifest.Elements("uses-permission")
                .Where(permission => (string?)permission.Attribute(UnityLibraryManifest.Android + "name") == Internet)
                .ToList();
            foreach (XElement permission in internet)
            {
                permission.Remove();
            }

            return internet.Count;
        }
    }
}
