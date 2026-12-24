using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.PackParts
{
    /// <summary>
    /// A Jam pack of the engine with the grades of its levels, every one of which the engine loads, and the maps that carry a
    /// player's progress to it from its first version, one version at a time (Q120).
    /// </summary>
    public sealed class GradedPack
    {
        private readonly PackFile _pack;
        private readonly PresentationFile _grades;
        private readonly PackIndex _index;
        private readonly IReadOnlyList<PackMap> _maps;

        private GradedPack(PackFile pack, PresentationFile grades, PackIndex index, IReadOnlyList<PackMap> maps)
        {
            _pack = pack;
            _grades = grades;
            _index = index;
            _maps = maps;
        }

        public int LevelCount => _pack.Levels.Count;

        /// <summary>
        /// The pack, the grades and the maps the files hold. Refused: files that do not read, a pack and grades that are not
        /// about the same Jam levels, and maps that do not lead from the pack's first version to this one.
        /// </summary>
        public static GradedPack Read(string packText, string presentationText, IEnumerable<string> mapTexts)
        {
            PackFile pack = PackJson.Read(packText) is PackReadResult.Read packRead
                ? packRead.File
                : throw new PackRefusedException("the pack file does not read");
            PresentationFile grades = PresentationJson.Read(presentationText) is PresentationReadResult.Read gradesRead
                ? gradesRead.File
                : throw new PackRefusedException("the presentation file does not read");
            if (pack.Game != GameKind.Jam || grades.Game != GameKind.Jam || grades.Pack != pack.Pack)
            {
                throw new PackRefusedException("the files are not one Jam pack's");
            }

            bool gradesEveryLevel = pack.Levels.Select(level => (level.Level, level.Fingerprint))
                .SequenceEqual(grades.Levels.Select(level => (level.Level, level.Fingerprint)));
            if (!gradesEveryLevel)
            {
                throw new PackRefusedException("the presentation file grades other levels than the pack holds");
            }

            return new GradedPack(pack, grades, IndexOf(pack), MapsTo(pack, mapTexts));
        }

        /// <summary>
        /// The pack's index, its maps, and each part's levels and grades. The revisions a pack has replaced stay out: the game
        /// plays none.
        /// </summary>
        public IEnumerable<PartFile> InParts()
        {
            yield return new PartFile(new LevelTextName.Index(_pack.Pack).FileName, PackIndexJson.Write(_index));
            foreach (PackMap map in _maps)
            {
                yield return new PartFile(new LevelTextName.Map(_pack.Pack, map.NewVersion).FileName, PackMapJson.Write(map));
            }

            for (int number = 0; number < PackPart.CountFor(LevelCount); number++)
            {
                var part = new PackPart(number);
                yield return new PartFile(new LevelTextName.PartLevels(_pack.Pack, part).FileName, PackJson.Write(new PackFile(
                    _pack.Game,
                    _pack.Pack,
                    _pack.PackVersion,
                    _pack.RulesVersion,
                    _pack.GeneratorVersion,
                    levels: LevelsOf(part, _pack.Levels),
                    retired: ReadOnlyArray.Empty<PackLevel>())));
                yield return new PartFile(
                    new LevelTextName.PartGrades(_pack.Pack, part).FileName,
                    PresentationJson.Write(new PresentationFile(_grades.Game, _grades.Pack, LevelsOf(part, _grades.Levels))));
            }
        }

        private static ReadOnlyArray<T> LevelsOf<T>(PackPart part, ReadOnlyArray<T> levels) =>
            ReadOnlyArray.CopyOf(levels.Skip(part.Number * PackPart.Levels).Take(PackPart.Levels));

        /// <summary>The maps in the order of their versions, each of which begins with the levels the one before it ends with.</summary>
        private static List<PackMap> MapsTo(PackFile pack, IEnumerable<string> texts)
        {
            List<PackMap> maps = texts
                .Select(text => PackMapJson.Read(text) is PackMapReadResult.Read read ? read.Map : throw new PackRefusedException("a pack map does not read"))
                .OrderBy(map => map.NewVersion.Value)
                .ToList();
            if (maps.Exists(map => map.Game != pack.Game || map.Pack != pack.Pack))
            {
                throw new PackRefusedException("a pack map is another pack's");
            }

            if (!maps.Select(map => map.NewVersion.Value).SequenceEqual(Enumerable.Range(2, pack.PackVersion.Value - 1)))
            {
                throw new PackRefusedException("the pack maps are not one to each version after the first");
            }

            IEnumerable<LevelIndex> reached = pack.Levels.Select(level => level.Slot);
            foreach (PackMap map in Enumerable.Reverse(maps))
            {
                if (!SlotsBut(SlotChange.Dropped, map).SequenceEqual(reached))
                {
                    throw new PackRefusedException("the pack map to version " + map.NewVersion.ToString() + " leads to other levels than that version has");
                }

                reached = SlotsBut(SlotChange.Added, map);
            }

            return maps;
        }

        /// <summary>The map's slots without those of the change: without the dropped ones those of its new version, without the added ones those of the version before.</summary>
        private static IEnumerable<LevelIndex> SlotsBut(SlotChange change, PackMap map) => map.Slots.Where(slot => slot.Change != change).Select(slot => slot.Slot);

        private static PackIndex IndexOf(PackFile pack)
        {
            if (!(LotPackLoader.Load(pack) is LotPackLoadResult.Loaded loaded))
            {
                throw new PackRefusedException("the engine does not load every level of the pack");
            }

            var slots = new List<SlotKind>();
            foreach (PackedLot level in loaded.Pack.Levels)
            {
                slots.AddRange(Enumerable.Repeat(SlotKind.Empty, level.Slot.Value - slots.Count));
                slots.Add(level.Lot.IsCoveredLevel ? SlotKind.Covered : SlotKind.Plain);
            }

            return new PackIndex(pack.Pack, pack.PackVersion, ReadOnlyArray.CopyOf(slots));
        }
    }
}
