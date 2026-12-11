using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// Q177: the app icon is L2 Tarp at every size Unity's Android icon settings take, as ProjectSetup gives it: the
    /// adaptive icon's background and foreground, and the round and legacy icons Android 7.1 shows. Each file is imported
    /// as it is and is as large as its size, and the folder holds no other. Android 13's own icons, in
    /// Assets/Plugins/Android/ThemedIcon.androidlib, take Unity's two layers by the names Unity's own icon template gives
    /// them. The .NET ThemedIconTests read the library's files.
    /// </summary>
    [HostileCulture]
    public sealed class AppIconTests
    {
        private const string IconFolder = "Assets/CoveredLot/Icons/Android/";

        /// <summary>Android 13's own icons, in the themed icon's library.</summary>
        private const string ThemedIconFolder = "Assets/Plugins/Android/ThemedIcon.androidlib/src/main/res/mipmap-anydpi-v33/";

        private static readonly XNamespace AndroidNamespace = "http://schemas.android.com/apk/res/android";

        /// <summary>The adaptive icon's sizes, 108 dp from xxxhdpi down to ldpi, in Unity's order.</summary>
        private static readonly int[] AdaptiveSizes = { 432, 324, 216, 162, 108, 81 };

        /// <summary>The round and legacy icons' sizes, 48 dp from xxxhdpi down to ldpi, in Unity's order.</summary>
        private static readonly int[] LegacySizes = { 192, 144, 96, 72, 48, 36 };

        [Test]
        public void Each_size_of_the_adaptive_icon_takes_L2_s_background_and_foreground()
        {
            Assert.That(
                FilesBySize(AndroidPlatformIconKind.Adaptive),
                Is.EqualTo(AdaptiveSizes.Select(size => Expected(size, "adaptive-background", "adaptive-foreground"))));
        }

#pragma warning disable CS0618 // Obsolete in Unity's API, the round and legacy icons are what Android 7.1 shows.
        [Test]
        public void Each_size_of_the_round_icon_takes_L2_s_round_file()
        {
            Assert.That(FilesBySize(AndroidPlatformIconKind.Round), Is.EqualTo(LegacySizes.Select(size => Expected(size, "round"))));
        }

        [Test]
        public void Each_size_of_the_legacy_icon_takes_L2_s_square_file()
        {
            Assert.That(FilesBySize(AndroidPlatformIconKind.Legacy), Is.EqualTo(LegacySizes.Select(size => Expected(size, "legacy"))));
        }
#pragma warning restore CS0618

        [Test]
        public void The_icon_folder_holds_each_layer_at_each_size_alone_each_imported_as_it_is()
        {
            IReadOnlyList<string> files = AdaptiveSizes
                .SelectMany(size => new[] { IconFile("adaptive-background", size), IconFile("adaptive-foreground", size) })
                .Concat(LegacySizes.SelectMany(size => new[] { IconFile("legacy", size), IconFile("round", size) }))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();

            Assert.That(
                Directory.EnumerateFiles(IconFolder, "*.png").Select(path => path.Replace('\\', '/')).OrderBy(path => path, StringComparer.Ordinal),
                Is.EqualTo(files),
                "the icon folder's files");
            Assert.That(files.Select(ImportOf), Is.EqualTo(files.Select(path => path + ": " + AsItIs(SizeIn(path)))));
        }

        /// <summary>
        /// Android 13's icons hold the two layers Unity writes, by the names Unity's own adaptive icon gives them (its
        /// template's mipmap-anydpi-v26), then the monochrome layer. A Unity that names them otherwise fails here rather than
        /// on a phone's home screen.
        /// </summary>
        [TestCase("app_icon")]
        [TestCase("app_icon_round")]
        public void Android_13_s_icon_takes_Unity_s_two_layers_by_the_names_Unity_gives_them(string icon)
        {
            string template = Path.Combine(
                BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None), "Apk", "res", "mipmap-anydpi-v26", icon + ".xml");

            Assert.That(Layers(ThemedIconFolder + icon + ".xml").Take(2), Is.EqualTo(Layers(template)));
        }

        /// <summary>Each size of an icon kind and its layers' files, as Unity's icon settings hold them.</summary>
        private static IEnumerable<string> FilesBySize(PlatformIconKind kind) =>
            PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind).Select(icon =>
                icon.width.ToString(CultureInfo.InvariantCulture) + ": "
                + string.Join(", ", icon.GetTextures().Select(texture => texture == null ? "none" : AssetDatabase.GetAssetPath(texture))));

        private static string Expected(int size, params string[] layers) =>
            size.ToString(CultureInfo.InvariantCulture) + ": " + string.Join(", ", layers.Select(layer => IconFile(layer, size)));

        private static string IconFile(string layer, int size) => IconFolder + layer + "-" + size.ToString(CultureInfo.InvariantCulture) + ".png";

        /// <summary>The size in a file's name, after its last hyphen.</summary>
        private static int SizeIn(string path) =>
            int.Parse(Path.GetFileNameWithoutExtension(path).Split('-').Last(), NumberStyles.None, CultureInfo.InvariantCulture);

        private static string AsItIs(int size) => FormattableString.Invariant(
            $"Default, no power-of-two scale, no mipmaps, sRGB, alpha is transparency, uncompressed, {size} x {size}");

        private static string ImportOf(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                return path + ": not imported as a texture";
            }

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            return path + ": " + string.Join(", ", new[]
            {
                importer.textureType == TextureImporterType.Default ? "Default" : importer.textureType.ToString(),
                importer.npotScale == TextureImporterNPOTScale.None ? "no power-of-two scale" : "scaled to a power of two",
                importer.mipmapEnabled ? "mipmaps" : "no mipmaps",
                importer.sRGBTexture ? "sRGB" : "linear",
                importer.alphaIsTransparency ? "alpha is transparency" : "alpha as it is",
                importer.textureCompression == TextureImporterCompression.Uncompressed ? "uncompressed" : importer.textureCompression.ToString(),
                FormattableString.Invariant($"{width} x {height}"),
            });
        }

        /// <summary>An adaptive icon's layers, each as its element's name and the drawable it names.</summary>
        private static IEnumerable<string> Layers(string path)
        {
            XElement icon = XDocument.Load(path).Root ?? throw new AssertionException(path + " has no root element.");
            return icon.Elements().Select(layer => layer.Name.LocalName + " " + (string?)layer.Attribute(AndroidNamespace + "drawable")).ToList();
        }
    }
}
