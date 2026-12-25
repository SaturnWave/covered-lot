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
    /// Q114: Android backs the player's progress up, to the cloud and to a new phone, and nothing else of the game's. The
    /// Android library BackupOfProgress.androidlib turns the backup on and names the files it takes, three times: for the
    /// cloud backup and for the transfer to a new phone from Android 12, and for both on Android 11 and lower. A list that
    /// includes a file takes none that it does not include, so what stays on the phone is what no list names; each file
    /// the game keeps stands here on the one side or on the other. These tests read the library's files and its .meta;
    /// tools/check-backup.sh reads what a phone gets. The release build has BackupOff.androidlib in this one's place
    /// (<see cref="AndroidBackupTests"/>).
    /// </summary>
    public sealed class AndroidProgressBackupTests
    {
        private const string LibraryRoot = "Assets/Plugins/Android/BackupOfProgress.androidlib";
        private const string LibraryFolder = LibraryRoot + "/src/main/";
        private const string BackupRules = "covered_lot_progress_backup_rules";
        private const string ExtractionRules = "covered_lot_progress_extraction_rules";

        /// <summary>The folder of the app's in which Unity's Application.persistentDataPath lies, as Android's rules name it.</summary>
        private const string SaveFolder = "external";

        /// <summary>The files that hold the player's progress and what they chose, in ordinal order.</summary>
        private static readonly string[] Progress =
        {
            "covered-lot-daily.json",
            "covered-lot-insight.json",
            "covered-lot-language.json",
            "covered-lot-lives.json",
            "covered-lot-save.json",
            "covered-lot-shop.json",
            "covered-lot-tags.json",
        };

        /// <summary>
        /// The files that stay on the phone, in ordinal order. The account's code, the duels and the league belong to the
        /// player's account online, whose session no backup takes: a new phone has an account of its own. The notes for
        /// the ads between levels are no progress. The note of the play data that went to the statistics belongs to the
        /// choice to share it, which each phone asks for anew, and so does the note of when the game last asked whose fault a
        /// fail was. The others are the closed test's: its save, which holds the tester's code, and its play data, which no
        /// backup may bring back once the player has had it deleted.
        /// </summary>
        private static readonly string[] StayOnThePhone =
        {
            "covered-lot-account.json",
            "covered-lot-ads.json",
            "covered-lot-duels.json",
            "covered-lot-league.json",
            "covered-lot-link.json",
            "covered-lot-statistics.json",
            "covered-lot-survey.json",
            "greybox-attempts.txt",
            "greybox-consent.txt",
            "greybox-counters.txt",
            "greybox-erase.txt",
            "greybox-outbox.json",
            "greybox-save.txt",
        };

        /// <summary>The name of a file the game keeps, as its code declares it.</summary>
        private static readonly Regex KeptFileName = new("const string [A-Za-z]*FileName = \"(?<name>[^\"]+)\";", RegexOptions.CultureInvariant);

        private static XNamespace AndroidNamespace => "http://schemas.android.com/apk/res/android";

        /// <summary>A new file has to be put on the one side or on the other: what holds the player's progress goes into the library's three lists.</summary>
        [Fact]
        public void Every_file_the_game_keeps_is_backed_up_or_stays_on_the_phone_by_name()
        {
            string[] kept = Directory.EnumerateFiles(RepositoryLayout.FullPath("Assets/CoveredLot"), "*.cs", SearchOption.AllDirectories)
                .SelectMany(file => KeptFileName.Matches(File.ReadAllText(file)).Select(match => match.Groups["name"].Value))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(Progress.Concat(StayOnThePhone).OrderBy(name => name, StringComparer.Ordinal), kept);
        }

        [Theory]
        [InlineData(BackupRules, "full-backup-content")]
        [InlineData(ExtractionRules, "cloud-backup")]
        [InlineData(ExtractionRules, "device-transfer")]
        public void Each_list_includes_the_files_of_the_player_s_progress_one_by_one_and_nothing_else(string rules, string list)
        {
            XElement root = RootOf(RulesFile(rules));
            XElement found = root.Name.LocalName == list ? root : Assert.Single(root.Elements(list));

            Assert.Empty(found.Attributes());
            Assert.Equal(
                Progress.Select(name => "include domain=" + SaveFolder + " path=" + name),
                found.Elements().Select(rule => rule.Name.LocalName + " " + string.Join(" ", rule.Attributes().Select(attribute => attribute.Name + "=" + attribute.Value))));
        }

        /// <summary>Android takes everything in the way of a section that is missing, so both have to be there.</summary>
        [Fact]
        public void The_rules_from_Android_12_on_are_for_the_cloud_backup_and_the_transfer_to_a_new_phone_and_nothing_else()
        {
            XElement root = RootOf(RulesFile(ExtractionRules));

            Assert.Equal("data-extraction-rules", root.Name.LocalName);
            Assert.Equal(new[] { "cloud-backup", "device-transfer" }, root.Elements().Select(section => section.Name.LocalName));
        }

        [Fact]
        public void The_library_s_manifest_turns_the_backup_on_names_the_rules_for_every_Android_and_sets_nothing_else()
        {
            XElement manifest = RootOf(LibraryFolder + "AndroidManifest.xml");
            XElement application = Assert.Single(manifest.Elements());

            Assert.Equal("application", application.Name.LocalName);
            Assert.Equal(
                new[]
                {
                    (AndroidNamespace + "allowBackup", "true"),
                    (AndroidNamespace + "dataExtractionRules", "@xml/" + ExtractionRules),
                    (AndroidNamespace + "fullBackupContent", "@xml/" + BackupRules),
                },
                application.Attributes().Select(attribute => (attribute.Name, attribute.Value)).OrderBy(pair => pair.Name.ToString(), StringComparer.Ordinal));
            Assert.Empty(application.Elements());
        }

        /// <summary>A resource more, such as a copy of the rules for a newer Android in res/xml-v31, would stand in for these on the phones it names.</summary>
        [Fact]
        public void The_library_holds_its_gradle_file_the_manifest_and_the_two_rules_files_alone()
        {
            Assert.Equal(
                new[] { LibraryRoot + "/build.gradle", LibraryFolder + "AndroidManifest.xml", RulesFile(BackupRules), RulesFile(ExtractionRules) },
                Directory.EnumerateFiles(RepositoryLayout.FullPath(LibraryRoot), "*", SearchOption.AllDirectories)
                    .Select(RepositoryLayout.Relative)
                    .OrderBy(path => path, StringComparer.Ordinal));
        }

        /// <summary>An import setting of its own could leave Android out, as for the other library (<see cref="AndroidBackupTests"/>).</summary>
        [Fact]
        public void The_library_s_meta_holds_its_guid_alone_so_no_import_setting_leaves_android_out()
        {
            string[] lines = File.ReadAllLines(RepositoryLayout.FullPath(LibraryRoot + ".meta"));

            Assert.Equal(2, lines.Length);
            Assert.Equal("fileFormatVersion: 2", lines[0]);
            Assert.Matches("^guid: [0-9a-f]{32}$", lines[1]);
        }

        private static string RulesFile(string name) => LibraryFolder + "res/xml/" + name + ".xml";

        private static XElement RootOf(string relativePath) =>
            XDocument.Load(RepositoryLayout.FullPath(relativePath)).Root ?? throw new XunitException(relativePath + " has no root element.");
    }
}
