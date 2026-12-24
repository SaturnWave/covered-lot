using PuzzleCore.Records;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// The levels of an open catalogue by their places in the level list: the Example at place 0, and Level n at place n. A
    /// level may load only when its entry is asked for, so what a list or a count needs is known without the entry: how many
    /// there are, what each place is called, and each level's id and whether it is covered.
    /// </summary>
    public abstract class LevelEntries
    {
        private protected LevelEntries()
        {
        }

        /// <summary>How many places there are: the Example's and the levels'; 0 where no catalogue is open.</summary>
        public abstract int Count { get; }

        /// <summary>The entry at the place, below <see cref="Count"/>.</summary>
        public abstract CatalogueEntry this[int place] { get; }

        /// <summary>Whether a vehicle of the level starts under a cover (<see cref="CatalogueEntry.HasCovers"/>).</summary>
        public abstract bool HasCovers(LevelNumber level);

        public abstract LevelId IdOf(LevelNumber level);

        /// <summary>What the entry at a place of any list is called: the Example at place 0, and Level n at place n.</summary>
        public static EntryTitle TitleAt(int place) =>
            place == 0 ? new EntryTitle.Example() : new EntryTitle.Numbered(new LevelNumber(place));
    }
}
