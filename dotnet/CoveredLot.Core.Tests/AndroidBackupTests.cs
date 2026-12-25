using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using CoveredLot.Core.Tests.Support;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Q131: nothing of the release build's leaves the phone through Android's backup, as its privacy policy says; the
    /// other builds have the player's progress backed up (<see cref="AndroidProgressBackupTests"/>). The Android library
    /// BackupOff.androidlib, whose manifest the build merges into the app's, sets allowBackup to false, which stops the
    /// cloud backup, and on Android 11 and lower also adb backup and the transfer to a new device. From Android 12 a
    /// transfer ignores allowBackup, so the library names data extraction rules: the cloud backup and the transfer each
    /// exclude every domain whole and include nothing. adb backup there takes a debuggable app's data alone, which the
    /// release build is not. A transfer to or from an iPhone (Android 16 QPR2) takes an app's files only when allowBackup
    /// is true and the rules name the app on the iPhone, so the rules have no section for it. The manifest sets nothing
    /// else, a backup agent least of all, as its code would choose what it backs up whatever the rules say. These tests
    /// read the library's files and its .meta; tools/check-backup.sh reads what a phone gets, in the universal APK of the
    /// release bundle (tools/build-release.sh).
    /// </summary>
    public sealed class AndroidBackupTests
    {
        private const string LibraryRoot = "Assets/Plugins/Android/BackupOff.androidlib";
        private const string LibraryFolder = LibraryRoot + "/src/main/";
        private const string LibraryMeta = LibraryRoot + ".meta";
        private const string RulesName = "covered_lot_data_extraction_rules";

        /// <summary>Every domain of Android's data extraction rules, in the order the documentation lists them.</summary>
        private static readonly IReadOnlyList<string> Domains = new[]
        {
            "root", "file", "database", "sharedpref", "external", "device_root", "device_file", "device_database", "device_sharedpref",
        };

        private static XNamespace AndroidNamespace => "http://schemas.android.com/apk/res/android";

        /// <summary>
        /// Unity hands the whole folder to Gradle, which builds its manifest, its resources and any code into the
        /// app: a resource more, such as a copy of the rules for a newer Android in res/xml-v31, would stand in for
        /// these on the phones it names, and the tests below would not read it. The test reads the folder on disk
        /// rather than git's list of files, as Unity copies what is there.
        /// </summary>
        [Fact]
        public void The_library_holds_its_gradle_file_the_manifest_and_the_rules_alone()
        {
            Assert.Equal(
                new[]
                {
                    LibraryRoot + "/build.gradle",
                    LibraryFolder + "AndroidManifest.xml",
                    LibraryFolder + "res/xml/" + RulesName + ".xml",
                },
                Directory.EnumerateFiles(RepositoryLayout.FullPath(LibraryRoot), "*", SearchOption.AllDirectories)
                    .Select(RepositoryLayout.Relative)
                    .OrderBy(path => path, StringComparer.Ordinal));
        }

        [Fact]
        public void The_library_s_manifest_turns_backup_off_names_the_rules_and_sets_nothing_else()
        {
            XElement manifest = RootOf(LibraryFolder + "AndroidManifest.xml");
            XElement application = Assert.Single(manifest.Elements());

            Assert.Equal("application", application.Name.LocalName);
            Assert.Equal(
                new[] { (AndroidNamespace + "allowBackup", "false"), (AndroidNamespace + "dataExtractionRules", "@xml/" + RulesName) },
                application.Attributes().Select(attribute => (attribute.Name, attribute.Value)).OrderBy(pair => pair.Name.ToString(), StringComparer.Ordinal));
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

        /// <summary>
        /// Unity takes a folder named *.androidlib as an Android library by its name and builds it into the Android app,
        /// and the .meta it writes for one holds the folder's GUID alone. An import setting of its own could leave Android
        /// out, and then the manifest would never reach the app: this test fails on any such setting before a build does.
        /// When a Unity upgrade rewrites the .meta, a build shows whether the app still gets the manifest
        /// (tools/build-android.sh checks it), and this test then takes the new form.
        /// </summary>
        [Fact]
        public void The_library_s_meta_holds_its_guid_alone_so_no_import_setting_leaves_android_out()
        {
            string[] lines = File.ReadAllLines(RepositoryLayout.FullPath(LibraryMeta));

            Assert.Equal(2, lines.Length);
            Assert.Equal("fileFormatVersion: 2", lines[0]);
            Assert.Matches("^guid: [0-9a-f]{32}$", lines[1]);
        }

        private static XElement RootOf(string relativePath) =>
            XDocument.Load(RepositoryLayout.FullPath(relativePath)).Root ?? throw new XunitException(relativePath + " has no root element.");
    }
}
