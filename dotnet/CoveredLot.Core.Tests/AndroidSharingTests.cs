using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CoveredLot.Core.Tests.Support;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The picture SHARE sends of a solved Daily Lot (Q199) leaves the game's own files through a provider: the Android
    /// library SharedPicture.androidlib declares it, its class is the Java source SharedPicture.java beside the library, and
    /// the client calls that class by its name. Android makes every declared provider when the app starts, so one that names
    /// a class the app does not hold, or paths it cannot read, would stop the game at its start. These tests hold the three
    /// to the same names, and the provider to one folder of the cache, which no app can ask for by itself.
    /// tools/check-sharing.sh reads what a phone gets, in the development APK (tools/build-android.sh) and in the universal
    /// APK of the release bundle (tools/build-release.sh).
    /// </summary>
    public sealed class AndroidSharingTests
    {
        private const string LibraryRoot = "Assets/Plugins/Android/SharedPicture.androidlib";
        private const string LibraryFolder = LibraryRoot + "/src/main/";
        private const string JavaSource = "Assets/Plugins/Android/SharedPicture.java";
        private const string Client = "Assets/CoveredLot/Client/PhoneSharing.cs";
        private const string ProviderClass = "com.saturnwave.deduce.SharedPicture";
        private const string PathsName = "covered_lot_shared_picture";

        private static XNamespace AndroidNamespace => "http://schemas.android.com/apk/res/android";

        /// <summary>Unity hands the whole folder to Gradle, so a file more would reach the app unread by the tests below.</summary>
        [Fact]
        public void The_library_holds_its_gradle_file_the_manifest_and_the_paths_alone()
        {
            Assert.Equal(
                new[]
                {
                    LibraryRoot + "/build.gradle",
                    LibraryFolder + "AndroidManifest.xml",
                    LibraryFolder + "res/xml/" + PathsName + ".xml",
                },
                Directory.EnumerateFiles(RepositoryLayout.FullPath(LibraryRoot), "*", SearchOption.AllDirectories)
                    .Select(RepositoryLayout.Relative)
                    .OrderBy(path => path, StringComparer.Ordinal));
        }

        /// <summary>
        /// A provider for files refuses to start when it is exported or may grant no address, and takes its paths from the
        /// one meta-data of this name.
        /// </summary>
        [Fact]
        public void The_library_s_manifest_declares_the_provider_and_nothing_else()
        {
            XElement application = Assert.Single(RootOf(LibraryFolder + "AndroidManifest.xml").Elements());
            XElement provider = Assert.Single(application.Elements());
            XElement paths = Assert.Single(provider.Elements());

            Assert.Equal(("application", "provider", "meta-data"), (application.Name.LocalName, provider.Name.LocalName, paths.Name.LocalName));
            Assert.Empty(application.Attributes());
            Assert.Equal(
                new[] { "authorities=${applicationId}.sharedpicture", "exported=false", "grantUriPermissions=true", "name=" + ProviderClass },
                AttributesOf(provider));
            Assert.Equal(new[] { "name=android.support.FILE_PROVIDER_PATHS", "resource=@xml/" + PathsName }, AttributesOf(paths));
        }

        [Fact]
        public void The_provider_lends_from_one_folder_of_the_cache()
        {
            XElement paths = RootOf(LibraryFolder + "res/xml/" + PathsName + ".xml");
            XElement lent = Assert.Single(paths.Elements());

            Assert.Equal("cache-path", lent.Name.LocalName);
            Assert.Equal(new[] { "name=shared", "path=shared/" }, lent.Attributes().Select(attribute => attribute.Name + "=" + attribute.Value));
        }

        [Fact]
        public void The_Java_class_is_the_provider_s_and_lends_by_the_library_s_names()
        {
            string java = Text(JavaSource);

            Assert.Equal(ProviderClass, Captured(java, @"^package ([\w.]+);") + "." + Captured(java, @"^public final class (\w+) extends FileProvider \{"));
            Assert.Equal(".sharedpicture", Captured(java, "AUTHORITY_SUFFIX = \"([^\"]*)\";"));
            Assert.Equal("shared", Captured(java, "FOLDER = \"([^\"]*)\";"));
        }

        /// <summary>The call goes by names and by the order of its values, which no compiler compares.</summary>
        [Fact]
        public void The_client_calls_the_class_by_its_name_with_its_values_in_their_order()
        {
            string client = Text(Client);

            Assert.Equal("Activity activity, String title, byte[] png", Captured(Text(JavaSource), @"public static void send\(([^)]*)\)"));
            Assert.Equal(ProviderClass, Captured(client, "new AndroidJavaClass\\(\"(com\\.[^\"]*)\"\\)"));
            Assert.Equal("AndroidApplication.currentActivity, title, bytes", Captured(client, "CallStatic\\(\"send\", ([^)]*)\\);"));
        }

        /// <summary>
        /// Unity builds a library, and a Java source under Assets/Plugins/Android, into the Android app by the name and the
        /// place; an import setting of its own could leave Android out (AndroidBackupTests says more).
        /// </summary>
        [Theory]
        [InlineData(LibraryRoot)]
        [InlineData(JavaSource)]
        public void Each_meta_holds_its_guid_alone_so_no_import_setting_leaves_android_out(string asset)
        {
            string[] lines = File.ReadAllLines(RepositoryLayout.FullPath(asset + ".meta"));

            Assert.Equal(2, lines.Length);
            Assert.Equal("fileFormatVersion: 2", lines[0]);
            Assert.Matches("^guid: [0-9a-f]{32}$", lines[1]);
        }

        /// <summary>The element's attributes as "name=value", by name, each of Android's namespace.</summary>
        private static IReadOnlyList<string> AttributesOf(XElement element)
        {
            Assert.All(element.Attributes(), attribute => Assert.Equal(AndroidNamespace, attribute.Name.Namespace));

            return element.Attributes().Select(attribute => attribute.Name.LocalName + "=" + attribute.Value).OrderBy(text => text, StringComparer.Ordinal).ToList();
        }

        private static string Text(string relativePath) => File.ReadAllText(RepositoryLayout.FullPath(relativePath));

        /// <summary>What the pattern's one group takes from the text's one match.</summary>
        private static string Captured(string text, string pattern) =>
            Assert.Single(Regex.Matches(text, pattern, RegexOptions.Multiline | RegexOptions.CultureInvariant)).Groups[1].Value;

        private static XElement RootOf(string relativePath) =>
            XDocument.Load(RepositoryLayout.FullPath(relativePath)).Root ?? throw new XunitException(relativePath + " has no root element.");
    }
}
