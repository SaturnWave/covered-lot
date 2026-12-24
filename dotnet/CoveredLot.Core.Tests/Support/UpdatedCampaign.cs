extern alias packparts;

using System;
using System.Collections.Generic;
using System.Linq;
using packparts::CoveredLot.PackParts;
using PuzzleCore;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The campaign after two updates the game never had (Q120, P15 item 9), made from the one it ships and staged by the same
    /// tool, with its maps. Version 2 has no level at slot 3, where Level 4 was; it has that level's board at slot 10, in
    /// place of Level 11's, and Level 11's at slot 145, which was empty. Version 3 has a level at slot 3 again, and one more
    /// past the last, at slot 1100.
    /// </summary>
    internal static class UpdatedCampaign
    {
        private const int DroppedSlot = 3;
        private const int ReplacedSlot = 10;
        private const int EmptySlot = 145;
        private const int PastTheLastSlot = 1100;

        private static readonly Lazy<(FakeLevelTexts Two, FakeLevelTexts Three)> VersionsOnce = new(Versions);

        public static FakeLevelTexts VersionTwo => VersionsOnce.Value.Two;

        public static FakeLevelTexts VersionThree => VersionsOnce.Value.Three;

        private static (FakeLevelTexts Two, FakeLevelTexts Three) Versions()
        {
            SortedDictionary<int, GradedLevel> levels = new(ShippedCampaign.Pack.Levels
                .Zip(ShippedCampaign.Grades.Levels, (level, grades) => new GradedLevel(level, grades))
                .ToDictionary(level => level.Level.Slot.Value));
            GradedLevel fourth = levels[DroppedSlot];
            GradedLevel eleventh = levels[ReplacedSlot];

            _ = levels.Remove(DroppedSlot);
            levels[ReplacedSlot] = fourth.At(ReplacedSlot);
            levels[EmptySlot] = eleventh.At(EmptySlot);
            PackFile two = PackOf(2, levels.Values);
            PackMap toTwo = PackMap.Between(released: ShippedCampaign.Pack, next: two);
            FakeLevelTexts versionTwo = Staged(two, levels.Values, toTwo);

            levels[DroppedSlot] = fourth;
            levels[PastTheLastSlot] = eleventh.At(PastTheLastSlot);
            PackFile three = PackOf(3, levels.Values);
            return (versionTwo, Staged(three, levels.Values, toTwo, PackMap.Between(released: two, next: three)));
        }

        private static PackFile PackOf(int version, IEnumerable<GradedLevel> levels)
        {
            PackFile shipped = ShippedCampaign.Pack;
            return new PackFile(shipped.Game, shipped.Pack, new PackVersion(version), shipped.RulesVersion, shipped.GeneratorVersion,
                levels: ReadOnlyArray.CopyOf(levels.Select(level => level.Level)), retired: ReadOnlyArray.Empty<PackLevel>());
        }

        /// <summary>The game's texts with the pack's files in place of the campaign's.</summary>
        private static FakeLevelTexts Staged(PackFile pack, IEnumerable<GradedLevel> levels, params PackMap[] maps)
        {
            var grades = new PresentationFile(pack.Game, pack.Pack, ReadOnlyArray.CopyOf(levels.Select(level => level.Grades)));
            return GradedPack.Read(PackJson.Write(pack), PresentationJson.Write(grades), maps.Select(PackMapJson.Write))
                .InParts()
                .Aggregate(FakeLevelTexts.Shipped(), (texts, file) => texts.WithCampaignFile(file.Path, file.Text));
        }

        /// <summary>A level of the pack with its grades.</summary>
        private sealed record GradedLevel(PackLevel Level, PresentationLevel Grades)
        {
            /// <summary>The level's board at another slot.</summary>
            public GradedLevel At(int number)
            {
                var slot = new LevelIndex(number);
                LevelId id = LevelId.For(ShippedCampaign.Pack.Pack, slot).TryGet(out LevelId level) ? level : throw new XunitException("The slot has no id.");
                return new GradedLevel(Level with { Level = id, Slot = slot }, Grades with { Level = id, Slot = slot });
            }
        }
    }
}
