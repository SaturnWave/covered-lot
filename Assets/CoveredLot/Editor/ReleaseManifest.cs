using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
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
        private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";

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

            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            XDocument manifest = XDocument.Load(manifestPath);
            XElement root = manifest.Root ?? throw new InvalidOperationException("ReleaseManifest: the unity library's manifest is empty.");
            List<XElement> internet = root.Elements("uses-permission").Where(permission => (string?)permission.Attribute(Android + "name") == Internet).ToList();
            foreach (XElement permission in internet)
            {
                permission.Remove();
            }

            var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), Indent = true };
            using (XmlWriter writer = XmlWriter.Create(manifestPath, settings))
            {
                manifest.Save(writer);
            }

            Debug.Log("ReleaseManifest: the release build's manifest asks for no INTERNET permission (" + internet.Count.ToString(CultureInfo.InvariantCulture) + " taken out).");
        }
    }
}
