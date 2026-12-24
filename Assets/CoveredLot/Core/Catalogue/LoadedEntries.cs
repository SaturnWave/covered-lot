using System;
using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>The levels of a catalogue that loads as a whole, as a form of the greybox test does.</summary>
    internal sealed class LoadedEntries : LevelEntries
    {
        private readonly ReadOnlyArray<CatalogueEntry> _entries;

        public LoadedEntries(ReadOnlyArray<CatalogueEntry> entries) => _entries = entries;

        /// <summary>No entry at all: where no catalogue is open.</summary>
        public static LoadedEntries None { get; } = new(ReadOnlyArray.Empty<CatalogueEntry>());

        public override int Count => _entries.Count;

        public override CatalogueEntry this[int place] => _entries[place];

        public override bool HasCovers(LevelNumber level) => _entries[level.Value].HasCovers;

        public override LevelId IdOf(LevelNumber level) =>
            _entries[level.Value].Reference.TryGet(out LevelRef? reference)
                ? reference.Level
                : throw new InvalidOperationException("A listed level's entry names its level.");
    }
}
