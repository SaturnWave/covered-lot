using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using CoveredLot.Core.Tests.Support;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Q131: nothing of the game's leaves the phone through Android's backup. The Android library BackupOff.androidlib,
    /// whose manifest the build merges into the app's, sets allowBackup to false, which stops the cloud backup and adb
    /// backup, and names data extraction rules for Android 12 and later, where a transfer to a new device ignores
    /// allowBackup: the cloud backup and the transfer each exclude every domain whole and include nothing. These tests read
    /// the library's files; tools/build-android.sh and tools/build-release.sh check the built APK's and bundle's manifests.
    /// </summary>
    public sealed class AndroidBackupTests
    {
        private const string LibraryFolder = "Assets/Plugins/Android/BackupOff.androidlib/src/main/";
        private const string RulesName = "covered_lot_data_extraction_rules";

        /// <summary>Every domain of Android's data extraction rules, in the order the documentation lists them.</summary>
        private static readonly IReadOnlyList<string> Domains = new[]
        {
            "root", "file", "database", "sharedpref", "external", "device_root", "device_file", "device_database", "device_sharedpref",
        };

        private static XNamespace AndroidNamespace => "http://schemas.android.com/apk/res/android";

        [Fact]
        public void The_library_s_manifest_turns_backup_off_and_names_the_rules()
        {
            XElement manifest = RootOf(LibraryFolder + "AndroidManifest.xml");
            XElement application = Assert.Single(manifest.Elements("application"));

            Assert.Equal("false", (string?)application.Attribute(AndroidNamespace + "allowBackup"));
            Assert.Equal("@xml/" + RulesName, (string?)application.Attribute(AndroidNamespace + "dataExtractionRules"));
            Assert.Empty(application.Elements());
        }

        [Fact]
        public void The_rules_cover_the_cloud_backup_and_the_transfer_to_a_new_device_and_nothing_else()
        {
            XElement rules = RootOf(LibraryFolder + "res/xml/" + RulesName + ".xml");

            Assert.Equal("data-extraction-rules", rules.Name.LocalName);
            Assert.Equal(new[] { "cloud-backup", "device-transfer" }, rules.Elements().Select(section => section.Name.LocalName));
        }

        [Theory]
        [InlineData("cloud-backup")]
        [InlineData("device-transfer")]
        public void Each_section_excludes_every_domain_whole_and_includes_nothing(string section)
        {
            XElement rules = RootOf(LibraryFolder + "res/xml/" + RulesName + ".xml");
            XElement found = Assert.Single(rules.Elements(section));

            Assert.All(found.Elements(), rule => Assert.Equal("exclude", rule.Name.LocalName));
            Assert.Equal(Domains.Select(domain => domain + " .").ToList(),
                found.Elements().Select(rule => (string?)rule.Attribute("domain") + " " + (string?)rule.Attribute("path")).ToList());
        }

        private static XElement RootOf(string relativePath) =>
            XDocument.Load(RepositoryLayout.FullPath(relativePath)).Root ?? throw new XunitException(relativePath + " has no root element.");
    }
}
