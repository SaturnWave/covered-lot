using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Search;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// One level the player can open: its title, its slot in the pack, the level the engine loaded and its par. Only the
    /// catalogue makes entries: the Example has no slot, and a listed level has the slot its presentation entry gives, and
    /// the reference and grades a record and the analytics name it by (P12 item 8).
    /// </summary>
    public sealed class CatalogueEntry
    {
        private CatalogueEntry(EntryTitle title, Option<LevelIndex> slot, LotLevel level, PeakPar peakPar, Option<LevelRef> reference, Option<LevelGrade> grade)
        {
            Title = title;
            Slot = slot;
            Level = level;
            PeakPar = peakPar;
            Reference = reference;
            Grade = grade;
        }

        public EntryTitle Title { get; }

        /// <summary>The level's slot in the pack, which the development line shows in four digits or more; None for the Example.</summary>
        public Option<LevelIndex> Slot { get; }

        public LotLevel Level { get; }

        public PeakPar PeakPar { get; }

        /// <summary>
        /// The level as a record names it: its form's pack, its id and the fingerprint its presentation entry gives. None for
        /// the Example, which belongs to no pack, so its attempts make no record.
        /// </summary>
        public Option<LevelRef> Reference { get; }

        /// <summary>The level's grades, as its presentation entry gives them; None for the Example.</summary>
        public Option<LevelGrade> Grade { get; }

        internal static CatalogueEntry ForExample(LotLevel level, PeakPar peakPar) =>
            new CatalogueEntry(new EntryTitle.Example(), Option.None<LevelIndex>(), level, peakPar, Option.None<LevelRef>(), Option.None<LevelGrade>());

        internal static CatalogueEntry ForListed(LevelNumber number, LevelIndex slot, LotLevel level, PeakPar peakPar, LevelRef reference, LevelGrade grade) =>
            new CatalogueEntry(new EntryTitle.Numbered(number), Option.Some(slot), level, peakPar, Option.Some(reference), Option.Some(grade));
    }
}
