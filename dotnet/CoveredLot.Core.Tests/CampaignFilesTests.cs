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
    /// The campaign as tools/sync-engine.sh stages it (P15 item 9): the index, a map to each version after the first and, for
    /// each 25 levels, their texts and their grades, exactly as dotnet/CoveredLot.PackParts writes them from the pack the parts
    /// make together; the index says of each level which slot it is at and whether it is covered, as the engine loads it. The
    /// tool refuses files that are not one pack, its grades and its maps, and its message quotes no level.
    /// </summary>
    public sealed class CampaignFilesTests
    {
        [Fact]
        public void The_files_are_what_the_tool_writes_from_the_pack_they_make_together()
        {
            Dictionary<string, string> written = GradedPack
                .Read(PackJson.Write(ShippedCampaign.Pack), PresentationJson.Write(ShippedCampaign.Grades), ShippedCampaign.Maps)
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

        [Fact]
        public void The_tool_refuses_maps_that_do_not_lead_from_the_first_version_to_the_pack_s()
        {
            PackFile first = ShippedCampaign.Pack;
            PackFile second = Revised(first, 2, first.Levels.Skip(1));
            string pack = PackJson.Write(second);
            string grades = PresentationJson.Write(new PresentationFile(first.Game, first.Pack, ReadOnlyArray.CopyOf(ShippedCampaign.Grades.Levels.Skip(1))));
            string toSecond = PackMapJson.Write(PackMap.Between(released: first, next: second));
            string toThird = PackMapJson.Write(PackMap.Between(released: second, next: Revised(first, 3, first.Levels)));
            string toOtherLevels = PackMapJson.Write(PackMap.Between(released: first, next: Revised(first, 2, first.Levels.Skip(2))));

            Assert.Equal("a pack map does not read", Refusal(pack, grades, "{}"));
            Assert.Equal("a pack map is another pack's", Refusal(pack, grades, toSecond.Replace("campaign-jam", "other-jam", StringComparison.Ordinal)));
            Assert.Equal("the pack maps are not one to each version after the first", Refusal(pack, grades));
            Assert.Equal("the pack maps are not one to each version after the first", Refusal(pack, grades, toSecond, toThird));
            Assert.Equal("the pack map to version 2 leads to other levels than that version has", Refusal(pack, grades, toOtherLevels));
            Assert.Contains("campaign-jam/map-2.json", GradedPack.Read(pack, grades, new[] { toSecond }).InParts().Select(file => file.Path));
        }

        /// <summary>The pack at another version, with these of its levels.</summary>
        private static PackFile Revised(PackFile pack, int version, IEnumerable<PackLevel> levels) => new(
            pack.Game, pack.Pack, new PackVersion(version), pack.RulesVersion, pack.GeneratorVersion,
            levels: ReadOnlyArray.CopyOf(levels), retired: ReadOnlyArray.Empty<PackLevel>());

        private static string Refusal(string pack, string grades, params string[] maps) =>
            Assert.Throws<PackRefusedException>(() => GradedPack.Read(pack, grades, maps)).Message;

        private static List<string> Sorted(IEnumerable<string> paths) => paths.OrderBy(path => path, StringComparer.Ordinal).ToList();
    }
}
