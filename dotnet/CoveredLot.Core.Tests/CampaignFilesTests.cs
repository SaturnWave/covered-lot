extern alias packparts;

using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Tests.Support;
using packparts::CoveredLot.PackParts;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Packs;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The campaign as tools/sync-engine.sh stages it (P15 item 9): the index and, for each 25 levels, their texts and their
    /// grades, exactly as dotnet/CoveredLot.PackParts writes them from the pack the parts make together; the index says of
    /// each level which slot it is at and whether it is covered, as the engine loads it. The tool refuses files that are not
    /// one pack and its grades, and its message quotes no level.
    /// </summary>
    public sealed class CampaignFilesTests
    {
        [Fact]
        public void The_files_are_what_the_tool_writes_from_the_pack_they_make_together()
        {
            Dictionary<string, string> written = GradedPack.Read(PackJson.Write(ShippedCampaign.Pack), PresentationJson.Write(ShippedCampaign.Grades))
                .InParts()
                .ToDictionary(file => file.Path, file => file.Text, StringComparer.Ordinal);

            Assert.Equal(Sorted(written.Keys), Sorted(ShippedCampaign.Texts.Keys));
            Assert.Empty(written.Where(file => ShippedCampaign.Texts[file.Key] != file.Value).Select(file => file.Key));
        }

        [Fact]
        public void Each_part_but_the_last_holds_25_levels_and_the_grades_of_the_same()
        {
            IReadOnlyList<string> levels = ShippedCampaign.Parts("levels-");
            IReadOnlyList<string> grades = ShippedCampaign.Parts("grades-");

            Assert.Equal(PackPart.CountFor(ShippedCampaign.Pack.Levels.Count), levels.Count);
            Assert.Equal(levels.Count, grades.Count);
            Assert.All(levels.SkipLast(1), part => Assert.Equal(PackPart.Levels, ShippedCampaign.PackAt(part).Levels.Count));
            Assert.All(levels.Zip(grades), part => Assert.Equal(
                ShippedCampaign.PackAt(part.First).Levels.Select(level => (level.Level, level.Slot, level.Fingerprint)),
                ShippedCampaign.GradesAt(part.Second).Levels.Select(level => (level.Level, level.Slot, level.Fingerprint))));
        }

        [Fact]
        public void The_index_knows_each_level_s_slot_and_covers_as_the_engine_loads_it()
        {
            PackIndex index = ShippedCampaign.Index;
            LotPack loaded = Assert.IsType<LotPackLoadResult.Loaded>(LotPackLoader.Load(ShippedCampaign.Pack)).Pack;

            Assert.Equal(ShippedCampaign.Pack.Pack, index.Pack);
            Assert.Equal(ShippedCampaign.Pack.PackVersion, index.Version);
            Assert.Equal(
                loaded.Levels.Select(level => (level.Level, level.Slot, level.Lot.IsCoveredLevel)),
                Enumerable.Range(1, index.LevelCount).Select(number => new LevelNumber(number)).Select(level => (index.IdOf(level), index.SlotOf(level), index.HasCovers(level))));
        }

        [Fact]
        public void The_tool_refuses_files_that_are_not_one_pack_and_its_grades()
        {
            string pack = PackJson.Write(ShippedCampaign.Pack);
            string grades = PresentationJson.Write(ShippedCampaign.Grades);
            string otherGrades = ShippedLevels.PresentationText();
            string fewerGrades = PresentationJson.Write(new PresentationFile(
                ShippedCampaign.Grades.Game, ShippedCampaign.Grades.Pack, ReadOnlyArray.CopyOf(ShippedCampaign.Grades.Levels.Skip(1))));

            Assert.Equal("the pack file does not read", Refusal("{}", grades));
            Assert.Equal("the presentation file does not read", Refusal(pack, pack));
            Assert.Equal("the files are not one Jam pack's", Refusal(pack, otherGrades));
            Assert.Equal("the presentation file grades other levels than the pack holds", Refusal(pack, fewerGrades));
        }

        private static string Refusal(string pack, string grades) => Assert.Throws<PackRefusedException>(() => GradedPack.Read(pack, grades)).Message;

        private static List<string> Sorted(IEnumerable<string> paths) => paths.OrderBy(path => path, StringComparer.Ordinal).ToList();
    }
}
