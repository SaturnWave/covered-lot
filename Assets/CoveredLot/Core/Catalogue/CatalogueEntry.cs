using System.Linq;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// One level the player can open: its title, its slot in the pack, the level the engine loaded and its par. The
    /// catalogue makes the entries of its list: the Example has no slot, and a listed level has the slot its presentation
    /// entry gives, and its listing: the reference and grades a record and the analytics name it by (P12 item 8). A Daily
    /// Lot's entry and a duel's are made from the board the server served (<see cref="Daily.DailyLot"/>,
    /// <see cref="Duels.DuelLot"/>) and stand in no list.
    /// </summary>
    public sealed class CatalogueEntry
    {
        private CatalogueEntry(EntryTitle title, Option<LevelIndex> slot, LotLevel level, PeakPar peakPar, Option<LevelRef> reference, Option<LevelListing> listing)
        {
            Title = title;
            Slot = slot;
            Level = level;
            PeakPar = peakPar;
            Reference = reference;
            Listing = listing;
        }

        public EntryTitle Title { get; }

        /// <summary>The level's slot in the pack, which the development line shows in four digits or more; None for the Example, a Daily Lot and a duel's.</summary>
        public Option<LevelIndex> Slot { get; }

        public LotLevel Level { get; }

        /// <summary>Whether a vehicle of the level starts under a cover: a covered level, to its reward, the play data and Insight.</summary>
        public bool HasCovers => Level.Vehicles.Any(vehicle => vehicle.StartsCovered);

        public PeakPar PeakPar { get; }

        /// <summary>
        /// The level as a record of an attempt at it names it. None for the Example, which belongs to no pack, so its attempts
        /// make no record.
        /// </summary>
        public Option<LevelRef> Reference { get; }

        /// <summary>
        /// What the level's presentation entry gives a record and the analytics: the level's reference and grades. None for
        /// the Example, and for a Daily Lot and a duel's lot, which no presentation entry lists.
        /// </summary>
        public Option<LevelListing> Listing { get; }

        internal static CatalogueEntry ForExample(LotLevel level, PeakPar peakPar) =>
            new CatalogueEntry(new EntryTitle.Example(), Option.None<LevelIndex>(), level, peakPar, Option.None<LevelRef>(), Option.None<LevelListing>());

        internal static CatalogueEntry ForListed(LevelNumber number, LevelIndex slot, LotLevel level, PeakPar peakPar, LevelListing listing) =>
            new CatalogueEntry(new EntryTitle.Numbered(number), Option.Some(slot), level, peakPar, Option.Some(listing.Reference), Option.Some(listing));

        internal static CatalogueEntry ForDaily(UtcDay day, LotLevel level, PeakPar peakPar, LevelRef reference) =>
            new CatalogueEntry(new EntryTitle.Daily(day), Option.None<LevelIndex>(), level, peakPar, Option.Some(reference), Option.None<LevelListing>());

        internal static CatalogueEntry ForDuel(LotLevel level, PeakPar peakPar, LevelRef reference) =>
            new CatalogueEntry(new EntryTitle.Duel(), Option.None<LevelIndex>(), level, peakPar, Option.Some(reference), Option.None<LevelListing>());
    }
}
