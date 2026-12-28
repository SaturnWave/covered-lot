using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace CoveredLot.EditorTools
{
    /// <summary>The manifest of the unity library in the Gradle project that Unity writes, before Gradle merges those of the other libraries into it.</summary>
    internal static class UnityLibraryManifest
    {
        /// <summary>The namespace of Android's own attributes.</summary>
        public static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";

        /// <summary>Changes the manifest of the unity library at the path, which Unity gives those that hear of a finished Gradle project.</summary>
        public static void Change(string library, Action<XElement> change)
        {
            string path = Path.Combine(library, "src", "main", "AndroidManifest.xml");
            XDocument manifest = XDocument.Load(path);
            change(manifest.Root ?? throw new InvalidOperationException("UnityLibraryManifest: the unity library's manifest is empty."));

            var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), Indent = true };
            using XmlWriter writer = XmlWriter.Create(path, settings);
            manifest.Save(writer);
        }
    }
}
