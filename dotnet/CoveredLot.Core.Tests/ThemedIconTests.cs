using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using CoveredLot.Core.Tests.Support;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Q177: the app icon's monochrome layer, which Android 13 and later draw for themed icons, tinted with the theme's
    /// colour. Unity 6000.3's icon settings take an adaptive icon's background and foreground alone, so the Android library
    /// ThemedIcon.androidlib gives Android 13 icons of its own, app_icon and app_icon_round in mipmap-anydpi-v33, which
    /// Android takes over Unity's mipmap-anydpi-v26 ones there: Unity's two layers by name, and the library's monochrome
    /// layer, a PNG at each density. These tests read the library's files; the EditMode AppIconTests hold the layers' names
    /// to Unity's own icon template, and ProjectSetup's icon settings to L2's files.
    /// </summary>
    public sealed class ThemedIconTests
    {
        private const string LibraryRoot = "Assets/Plugins/Android/ThemedIcon.androidlib";
        private const string LibraryFolder = LibraryRoot + "/src/main/";
        private const string LibraryMeta = LibraryRoot + ".meta";
        private const string LayerName = "covered_lot_icon_monochrome";

        /// <summary>The PNG format's first eight bytes.</summary>
        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        /// <summary>Each density's folder and the layer's size there: 108 dp at 0.75, 1, 1.5, 2, 3 and 4 pixels a dp.</summary>
        private static readonly IReadOnlyList<(string Density, int Pixels)> Densities = new[]
        {
            ("ldpi", 81), ("mdpi", 108), ("hdpi", 162), ("xhdpi", 216), ("xxhdpi", 324), ("xxxhdpi", 432),
        };

        private static XNamespace AndroidNamespace => "http://schemas.android.com/apk/res/android";

        /// <summary>
        /// Unity hands the whole folder to Gradle, which builds its resources into the app: a resource more, such as a
        /// second icon for some other Android, would reach phones these tests do not read. The test reads the folder on
        /// disk rather than git's list of files, as Unity copies what is there.
        /// </summary>
        [Fact]
        public void The_library_holds_its_gradle_file_its_manifest_two_icons_and_the_layer_at_each_density_alone()
        {
            IEnumerable<string> expected = new[]
                {
                    LibraryRoot + "/build.gradle",
                    LibraryFolder + "AndroidManifest.xml",
                    LibraryFolder + "res/mipmap-anydpi-v33/app_icon.xml",
                    LibraryFolder + "res/mipmap-anydpi-v33/app_icon_round.xml",
                }
                .Concat(Densities.Select(density => LayerPath(density.Density)))
                .OrderBy(path => path, StringComparer.Ordinal);

            Assert.Equal(
                expected,
                Directory.EnumerateFiles(RepositoryLayout.FullPath(LibraryRoot), "*", SearchOption.AllDirectories)
                    .Select(RepositoryLayout.Relative)
                    .OrderBy(path => path, StringComparer.Ordinal));
        }

        [Fact]
        public void The_library_s_manifest_adds_nothing_to_the_app_s()
        {
            XElement manifest = RootOf(LibraryFolder + "AndroidManifest.xml");

            Assert.Equal("manifest", manifest.Name.LocalName);
            Assert.Empty(manifest.Elements());
            Assert.DoesNotContain(manifest.Attributes(), attribute => !attribute.IsNamespaceDeclaration);
        }

        [Theory]
        [InlineData("app_icon")]
        [InlineData("app_icon_round")]
        public void Android_13_s_icon_holds_Unity_s_two_layers_and_the_monochrome_one(string icon)
        {
            XElement root = RootOf(LibraryFolder + "res/mipmap-anydpi-v33/" + icon + ".xml");

            Assert.Equal("adaptive-icon", root.Name.LocalName);
            Assert.Equal(
                new[] { "background @mipmap/ic_launcher_background", "foreground @mipmap/ic_launcher_foreground", "monochrome @mipmap/" + LayerName },
                root.Elements().Select(layer => layer.Name.LocalName + " " + (string?)layer.Attribute(AndroidNamespace + "drawable")));
        }

        [Fact]
        public void The_monochrome_layer_is_a_png_as_large_as_each_density_takes_108_dp()
        {
            Assert.Equal(
                Densities.Select(density => string.Create(CultureInfo.InvariantCulture, $"{density.Density} {density.Pixels} x {density.Pixels}")),
                Densities.Select(density => density.Density + " " + PngSize(LayerPath(density.Density))));
        }

        /// <summary>
        /// Unity takes a folder named *.androidlib as an Android library by its name, and the .meta it writes for one holds
        /// the folder's GUID alone; an import setting of its own could leave Android out, and the icons would never reach
        /// the app (see AndroidBackupTests for the same check on the backup library).
        /// </summary>
        [Fact]
        public void The_library_s_meta_holds_its_guid_alone_so_no_import_setting_leaves_android_out()
        {
            string[] lines = File.ReadAllLines(RepositoryLayout.FullPath(LibraryMeta));

            Assert.Equal(2, lines.Length);
            Assert.Equal("fileFormatVersion: 2", lines[0]);
            Assert.Matches("^guid: [0-9a-f]{32}$", lines[1]);
        }

        private static string LayerPath(string density) => LibraryFolder + "res/mipmap-" + density + "/" + LayerName + ".png";

        /// <summary>A PNG's width and height, from its header chunk, which follows the signature.</summary>
        private static string PngSize(string relativePath)
        {
            byte[] bytes = File.ReadAllBytes(RepositoryLayout.FullPath(relativePath));
            if (bytes.Length < 24 || !bytes.AsSpan(0, 8).SequenceEqual(PngSignature) || !bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8))
            {
                throw new XunitException(relativePath + " is not a PNG with its header chunk first.");
            }

            return string.Create(CultureInfo.InvariantCulture, $"{BigEndian(bytes, 16)} x {BigEndian(bytes, 20)}");
        }

        private static int BigEndian(byte[] bytes, int at) => (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];

        private static XElement RootOf(string relativePath) =>
            XDocument.Load(RepositoryLayout.FullPath(relativePath)).Root ?? throw new XunitException(relativePath + " has no root element.");
    }
}
