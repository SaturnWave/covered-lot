using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Packs;
using PuzzleCore.Records;

namespace CoveredLot.PackParts
{
    /// <summary>A Jam pack of the engine with the grades of its levels, every one of which the engine loads.</summary>
    public sealed class GradedPack
    {
        private readonly PackFile _pack;
        private readonly PresentationFile _grades;
        private readonly PackIndex _index;

        private GradedPack(PackFile pack, PresentationFile grades, PackIndex index)
        {
            _pack = pack;
            _grades = grades;
            _index = index;
        }

        public int LevelCount => _pack.Levels.Count;

        /// <summary>The pack and the grades the two files hold. Refused: files that do not read, or that are not about the same Jam levels.</summary>
        public static GradedPack Read(string packText, string presentationText)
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

            return new GradedPack(pack, grades, IndexOf(pack));
        }

        /// <summary>The pack's index, and each part's levels and grades. The revisions a pack has replaced stay out: the game plays none.</summary>
        public IEnumerable<PartFile> InParts()
        {
            yield return new PartFile(new LevelTextName.Index(_pack.Pack).FileName, PackIndexJson.Write(_index));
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
