using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The Cloud Code module's levels (Q171): it embeds every level text of the forms and the Example, byte for byte, under the
    /// name its reader looks up, and none of the campaign's, whose wins it does not judge; it reads each text the catalogue of
    /// a form asks for as the game's files hold it; it holds every level both
    /// forms list, by the reference the phone's records name, with the par the game gives it; and a record of each listed
    /// level with no action yet replays, which only a level found with its own fingerprint does, and is refused as not won.
    /// </summary>
    public sealed class CloudModuleLevelsTests
    {
        private const string EmbeddedFolder = "Levels/";

        private static readonly Lazy<ServerLevels> Levels = new(() => ServerLevels.Load(new EmbeddedLevelTexts()));

        [Fact]
        public void The_module_embeds_every_level_text_but_the_campaign_s_byte_for_byte()
        {
            Assembly module = typeof(EmbeddedLevelTexts).Assembly;
            Dictionary<string, string> embedded = module.GetManifestResourceNames()
                .ToDictionary(name => name.Replace('\\', '/'), name => name, StringComparer.Ordinal);
            Dictionary<string, string> shipped = Directory.EnumerateFiles(RepositoryLayout.FullPath(ShippedLevels.Folder), "*", SearchOption.AllDirectories)
                .Select(path => RepositoryLayout.Relative(path))
                .Where(path => !UnityAssets.IsHidden(path) && !path.EndsWith(".meta", StringComparison.Ordinal))
                .Where(path => !path.StartsWith(ShippedLevels.Folder + "/" + ShippedCampaign.PackName + "/", StringComparison.Ordinal))
                .ToDictionary(path => string.Concat(EmbeddedFolder, path.AsSpan(ShippedLevels.Folder.Length + 1)), path => path, StringComparer.Ordinal);

            Assert.NotEmpty(shipped);
            Assert.Equal(Sorted(shipped.Keys), Sorted(embedded.Keys));
            Assert.All(shipped, file => Assert.True(
                File.ReadAllBytes(RepositoryLayout.FullPath(file.Value)).AsSpan().SequenceEqual(Bytes(module, embedded[file.Key])),
                file.Value + " differs from the module's copy."));
        }

        [Fact]
        public void The_module_reads_each_level_text_the_catalogue_asks_for_as_the_game_s_files_hold_it()
        {
            var asked = new RecordingLevelTexts(new DiskLevelTexts());
            foreach (TestForm form in TestForms.All)
            {
                _ = LevelCatalogue.Load(asked, form);
            }

            var disk = new DiskLevelTexts();
            var embedded = new EmbeddedLevelTexts();
            Assert.NotEmpty(asked.Asked);
            Assert.All(asked.Asked, name => Assert.Equal(disk.Read(name), embedded.Read(name)));
        }

        [Fact]
        public void The_module_holds_every_level_both_forms_list_by_its_reference_with_its_par()
        {
            IReadOnlyList<CatalogueEntry> listed = ListedInEveryForm();

            Assert.Equal(2 * ShippedCatalogue.ListedLevelCount, listed.Count);
            Assert.Equal(listed.Count, Levels.Value.Count);
            Assert.All(listed, entry => Assert.Equal(
                entry.PeakPar.Bays.Value,
                Levels.Value.ParOf(Reference(entry)).TryGet(out PeakPar par) ? par.Bays.Value : -1));
        }

        [Fact]
        public void A_record_of_each_listed_level_with_no_action_yet_replays_and_is_refused_as_not_won()
        {
            var check = new WinCheck(Levels.Value);

            Assert.All(ListedInEveryForm(), entry => Assert.Equal(
                new WinVerdict.Refused(Refusal.NotWon),
                check.Judge(RecordJson.Write(RecordOf(new GameSession(entry)), ExitJson.Instance))));
        }

        /// <summary>Each form's Level 1 to N, form A's first.</summary>
        private static IReadOnlyList<CatalogueEntry> ListedInEveryForm() =>
            TestForms.All.SelectMany(form => ShippedCatalogue.Entries(form).Skip(1)).ToList();

        private static LevelRef Reference(CatalogueEntry entry) =>
            entry.Listing.TryGet(out LevelListing? listing)
                ? listing.Reference
                : throw new XunitException(CatalogueDescriptions.Entry(entry) + " is not listed.");

        private static ActionRecord<Exit> RecordOf(GameSession session) =>
            session.Record.TryGet(out ActionRecord<Exit>? record)
                ? record
                : throw new XunitException(CatalogueDescriptions.Entry(session.Entry) + " makes no record.");

        private static byte[] Bytes(Assembly module, string resource)
        {
            using Stream stream = module.GetManifestResourceStream(resource) ?? throw new XunitException(resource + " is not embedded.");
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            return bytes.ToArray();
        }

        private static IReadOnlyList<string> Sorted(IEnumerable<string> names) => names.OrderBy(name => name, StringComparer.Ordinal).ToList();
    }
}
