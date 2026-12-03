using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// One level the player can open: its title, its slot in the pack, the level the engine loaded and its par. Only the
    /// catalogue makes entries: the Example has no slot, and a listed level has the slot its presentation entry gives, and
    /// its listing: the reference and grades a record and the analytics name it by (P12 item 8).
    /// </summary>
    public sealed class CatalogueEntry
    {
        private CatalogueEntry(EntryTitle title, Option<LevelIndex> slot, LotLevel level, PeakPar peakPar, Option<LevelListing> listing)
        {
            Title = title;
            Slot = slot;
            Level = level;
            PeakPar = peakPar;
            Listing = listing;
        }

        public EntryTitle Title { get; }

        /// <summary>The level's slot in the pack, which the development line shows in four digits or more; None for the Example.</summary>
        public Option<LevelIndex> Slot { get; }

        public LotLevel Level { get; }

        public PeakPar PeakPar { get; }

        /// <summary>
        /// What the level's presentation entry gives a record and the analytics: the level's reference and grades. None for
        /// the Example, which belongs to no pack, so its attempts make no record.
        /// </summary>
        public Option<LevelListing> Listing { get; }

        internal static CatalogueEntry ForExample(LotLevel level, PeakPar peakPar) =>
            new CatalogueEntry(new EntryTitle.Example(), Option.None<LevelIndex>(), level, peakPar, Option.None<LevelListing>());

        internal static CatalogueEntry ForListed(LevelNumber number, LevelIndex slot, LotLevel level, PeakPar peakPar, LevelListing listing) =>
            new CatalogueEntry(new EntryTitle.Numbered(number), Option.Some(slot), level, peakPar, Option.Some(listing));
    }
}
