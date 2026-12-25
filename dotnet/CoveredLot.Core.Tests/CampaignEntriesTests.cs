using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Packs;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The campaign's levels in the game (P15 item 9): every one of them loads with the text, the slot, the fingerprint and
    /// the grade of the engine's pack, and a par its bays reach; a level reads the two files of its part, once while no
    /// level of another part is asked for, and what a list needs reads none; an index that is missing, broken or another
    /// pack's is the pack's problem, before the Example's; and a part that is missing is a fault that names it.
    /// </summary>
    public sealed class CampaignEntriesTests
    {
        private const string IndexFile = "campaign-jam/index.json";

        [Fact]
        public void Every_level_is_the_engine_s_with_its_slot_fingerprint_and_grade()
        {
            LevelEntries entries = Entries(new DiskLevelTexts());
            PackFile pack = ShippedCampaign.Pack;

            var wrong = new List<string>();
            for (int place = 1; place < entries.Count; place++)
            {
                CatalogueEntry entry = entries[place];
                PackLevel level = pack.Levels[place - 1];
                bool same = entry.Listing.TryGet(out LevelListing? listing)
                    && listing.Reference.Pack == pack.Pack
                    && listing.Reference.Level == level.Level
                    && listing.Reference.Fingerprint == level.Fingerprint
                    && listing.PackVersion == pack.PackVersion
                    && listing.Grade == ShippedCampaign.Grades.Levels[place - 1].Grade
                    && entry.Slot == Option.Some(level.Slot)
                    && LotText.Write(entry.Level) == level.Text;
                bool parInReach = entry.PeakPar.Bays.Value >= 1 && entry.PeakPar.Bays.Value <= entry.Level.Bays.Value;
                if (!same || !parInReach)
                {
                    wrong.Add(CatalogueDescriptions.Entry(entry));
                }
            }

            Assert.Equal(pack.Levels.Count + 1, entries.Count);
            Assert.Empty(wrong);
        }

        [Fact]
        public void After_an_update_a_level_says_the_new_version_of_its_pack()
        {
            Assert.True(Entries(UpdatedCampaign.VersionTwo)[1].Listing.TryGet(out LevelListing? listing));

            Assert.Equal((new PackVersion(2), ShippedCampaign.Pack.Levels[0].Fingerprint), (listing.PackVersion, listing.Reference.Fingerprint));
        }

        [Fact]
        public void A_level_reads_the_files_of_its_part_once_until_another_part_s_is_asked_for()
        {
            var texts = new RecordingLevelTexts(new DiskLevelTexts());
            LevelEntries entries = Entries(texts);
            int toOpen = texts.Asked.Count;

            foreach (int place in new[] { 1, 25, 2, 26, 1083, 1 })
            {
                _ = entries[place];
            }

            Assert.Equal(new[] { IndexFile, "six-by-six.txt" }, texts.Asked.Take(toOpen).Select(name => name.FileName).Order(StringComparer.Ordinal));
            Assert.Equal(
                new[] { "00", "01", "43", "00" }.SelectMany(part => new[] { "campaign-jam/levels-" + part + ".json", "campaign-jam/grades-" + part + ".json" }),
                texts.Asked.Skip(toOpen).Select(name => name.FileName));
        }

        [Fact]
        public void What_a_list_needs_and_the_Example_read_no_part()
        {
            var texts = new RecordingLevelTexts(new DiskLevelTexts());
            LevelEntries entries = Entries(texts);
            int toOpen = texts.Asked.Count;

            int covered = Enumerable.Range(1, entries.Count - 1).Select(number => new LevelNumber(number)).Count(level => entries.HasCovers(level) && entries.IdOf(level).Value.Length > 0);
            _ = entries[0];

            Assert.Equal(375, covered);
            Assert.Equal(toOpen, texts.Asked.Count);
        }

        [Fact]
        public void An_index_that_is_missing_broken_or_another_pack_s_is_the_campaign_s_problem_before_the_Example_s()
        {
            FakeLevelTexts shipped = FakeLevelTexts.Shipped();
            string otherPack = ShippedCampaign.Texts[IndexFile].Replace("campaign-jam", "campaign-sort", StringComparison.Ordinal);

            Assert.Equal(new[] { "IndexUnreadable" }, ProblemsOf(shipped.WithoutCampaignFile(IndexFile)));
            Assert.Equal(new[] { "IndexUnreadable" }, ProblemsOf(shipped.WithCampaignFile(IndexFile, "{}")));
            Assert.Equal(new[] { "IndexUnreadable" }, ProblemsOf(shipped.WithCampaignFile(IndexFile, otherPack)));
            Assert.Equal(new[] { "IndexUnreadable", "LevelTextMissing(Example)" }, ProblemsOf(shipped.WithoutCampaignFile(IndexFile).WithoutExample()));
            Assert.Equal(new[] { "LevelTextMissing(Example)" }, ProblemsOf(shipped.WithoutExample()));
        }

        [Theory]
        [InlineData("campaign-jam/levels-01.json")]
        [InlineData("campaign-jam/grades-01.json")]
        public void A_part_that_does_not_load_is_a_fault_that_names_it_and_leaves_the_others(string file)
        {
            LevelEntries entries = Entries(FakeLevelTexts.Shipped().WithoutCampaignFile(file));

            InvalidOperationException fault = Assert.Throws<InvalidOperationException>(() => entries[26]);

            Assert.Equal("Part 01 of the pack campaign-jam does not load.", fault.Message);
            Assert.Equal("Level 51", CatalogueDescriptions.Title(entries[51].Title));
        }

        private static LevelEntries Entries(ILevelTexts texts) =>
            Assert.IsType<CatalogueResult.InParts>(LevelCatalogue.Load(texts, ShippedPack.Campaign)).Entries;

        private static IReadOnlyList<string> ProblemsOf(ILevelTexts texts) => CatalogueDescriptions.ProblemsOf(LevelCatalogue.Load(texts, ShippedPack.Campaign));
    }
}
