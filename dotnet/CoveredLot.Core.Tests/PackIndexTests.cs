using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A pack's index (PackIndex, PackIndexJson): the levels are numbered over the slots that have one, each level's id is its
    /// slot's, and the text reads back to the same index; a text with a fault is no index, at the path of its fault.
    /// </summary>
    public sealed class PackIndexTests
    {
        private const string Head = "{\"format\":\"covered-lot-pack-index\",\"formatVersion\":1,";

        private static readonly PackId Campaign = PackId.Parse("campaign-jam").TryGet(out PackId pack) ? pack : throw new XunitException("no pack id");

        /// <summary>Slots 0, 1, 3 and 5 have levels, that of slot 3 a covered one.</summary>
        private static PackIndex Sample => new(Campaign, new PackVersion(2),
            ReadOnlyArray.Of(SlotKind.Plain, SlotKind.Plain, SlotKind.Empty, SlotKind.Covered, SlotKind.Empty, SlotKind.Plain));

        [Fact]
        public void Level_n_is_the_nth_slot_with_a_level()
        {
            PackIndex index = Sample;

            Assert.Equal(4, index.LevelCount);
            Assert.Equal(new[] { 0, 1, 3, 5 }, Levels(index).Select(level => index.SlotOf(level).Value));
            Assert.Equal(new[] { "campaign-jam-0000", "campaign-jam-0001", "campaign-jam-0003", "campaign-jam-0005" }, Levels(index).Select(level => index.IdOf(level).Value));
            Assert.Equal(new[] { false, false, true, false }, Levels(index).Select(index.HasCovers));
        }

        [Fact]
        public void A_slot_s_level_has_its_number_and_a_slot_without_one_or_past_the_last_none()
        {
            PackIndex index = Sample;

            Assert.Equal(
                new[] { 1, 2, 0, 3, 0, 4, 0 },
                Enumerable.Range(0, 7).Select(slot => index.LevelAt(new LevelIndex(slot)).TryGet(out LevelNumber level) ? level.Value : 0));
        }

        [Fact]
        public void A_level_has_its_number_by_its_id_too_and_an_id_of_no_level_here_has_none()
        {
            PackIndex index = Sample;

            Assert.Equal(
                new[] { 1, 3, 0, 0, 0 },
                new[] { "campaign-jam-0000", "campaign-jam-0003", "campaign-jam-0004", "campaign-jam-0006", "greybox-jam-1-a-0000" }
                    .Select(id => index.NumberOf(FakeLevelTexts.Id(id)).TryGet(out LevelNumber level) ? level.Value : 0));
        }

        [Fact]
        public void An_index_ends_with_a_level_s_slot()
        {
            Assert.Throws<ArgumentException>(() => new PackIndex(Campaign, PackVersion.First, ReadOnlyArray.Empty<SlotKind>()));
            Assert.Throws<ArgumentException>(() => new PackIndex(Campaign, PackVersion.First, ReadOnlyArray.Of(SlotKind.Plain, SlotKind.Empty)));
        }

        [Fact]
        public void An_index_reads_back_from_its_text()
        {
            string text = PackIndexJson.Write(Sample);

            PackIndex read = Assert.IsType<FileLoadResult<PackIndex>.Loaded>(PackIndexJson.Read(text)).Value;

            Assert.Contains("\"slots\":\"PP-C-P\"", text, StringComparison.Ordinal);
            Assert.Equal(Campaign, read.Pack);
            Assert.Equal(new PackVersion(2), read.Version);
            Assert.Equal(Sample.Slots, read.Slots);
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"pc-pack\",\"formatVersion\":1,\"pack\":\"campaign-jam\",\"packVersion\":1,\"slots\":\"P\"}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-pack-index\",\"formatVersion\":2,\"pack\":\"campaign-jam\",\"packVersion\":1,\"slots\":\"P\"}", "$.formatVersion")]
        [InlineData(Head + "\"packVersion\":1,\"slots\":\"P\"}", "$.pack")]
        [InlineData(Head + "\"pack\":\"Campaign Jam\",\"packVersion\":1,\"slots\":\"P\"}", "$.pack")]
        [InlineData(Head + "\"pack\":\"campaign-jam\",\"packVersion\":0,\"slots\":\"P\"}", "$.packVersion")]
        [InlineData(Head + "\"pack\":\"campaign-jam\",\"packVersion\":1}", "$.slots")]
        [InlineData(Head + "\"pack\":\"campaign-jam\",\"packVersion\":1,\"slots\":\"\"}", "$.slots")]
        [InlineData(Head + "\"pack\":\"campaign-jam\",\"packVersion\":1,\"slots\":\"PC-\"}", "$.slots")]
        [InlineData(Head + "\"pack\":\"campaign-jam\",\"packVersion\":1,\"slots\":\"PcP\"}", "$.slots")]
        [InlineData(Head + "\"pack\":\"campaign-jam\",\"packVersion\":1,\"slots\":\"P\",\"levels\":1}", "$.levels")]
        public void A_text_with_a_fault_is_no_index_and_names_its_place(string text, string path)
        {
            FileLoadResult<PackIndex>.Invalid invalid = Assert.IsType<FileLoadResult<PackIndex>.Invalid>(PackIndexJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        private static LevelNumber[] Levels(PackIndex index) => Enumerable.Range(1, index.LevelCount).Select(number => new LevelNumber(number)).ToArray();
    }
}
