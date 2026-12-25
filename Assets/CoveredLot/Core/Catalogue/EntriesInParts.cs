using System;
using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Packs;
using PuzzleCore.Records;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>
    /// The levels of a pack in parts, as the campaign ships (P15 item 9). What a list needs is in the pack's index; a level
    /// loads with its part once its entry is asked for. One part is kept, the one asked for last, so a player who goes from
    /// level to level loads 25 levels once in 25 levels. The files are the game's own, so a part that does not load is a
    /// fault of the build, which the tests find by loading every part.
    /// </summary>
    internal sealed class EntriesInParts : LevelEntries
    {
        private readonly ILevelTexts _texts;
        private readonly PackIndex _index;
        private readonly CatalogueEntry _example;

        /// <summary>The part loaded last; None before the first.</summary>
        private Option<LoadedPart> _loaded = Option.None<LoadedPart>();

        public EntriesInParts(ILevelTexts texts, PackIndex index, CatalogueEntry example)
        {
            _texts = texts;
            _index = index;
            _example = example;
        }

        public override int Count => _index.LevelCount + 1;

        public override CatalogueEntry this[int place] => place == 0 ? _example : EntryOf(new LevelNumber(place));

        public override bool HasCovers(LevelNumber level) => _index.HasCovers(level);

        public override LevelId IdOf(LevelNumber level) => _index.IdOf(level);

        private CatalogueEntry EntryOf(LevelNumber level)
        {
            PackPart part = PackPart.Of(level);
            if (!_loaded.TryGet(out LoadedPart? loaded) || loaded.Part != part)
            {
                loaded = new LoadedPart(part, Load(part));
                _loaded = Option.Some(loaded);
            }

            return loaded.Entries[PackPart.PlaceOf(level)];
        }

        private ReadOnlyArray<CatalogueEntry> Load(PackPart part)
        {
            if (!_texts.Read(new LevelTextName.PartLevels(_index.Pack, part)).TryGet(out string? levelsText)
                || !_texts.Read(new LevelTextName.PartGrades(_index.Pack, part)).TryGet(out string? gradesText)
                || !(PackJson.Read(levelsText) is PackReadResult.Read levels)
                || !(PresentationJson.Read(gradesText) is PresentationReadResult.Read grades)
                || !(LotPackLoader.Load(levels.File) is LotPackLoadResult.Loaded loaded))
            {
                throw Fault(part);
            }

            var entries = new List<CatalogueEntry>();
            for (int place = 0; place < loaded.Pack.Levels.Count; place++)
            {
                var number = new LevelNumber((part.Number * PackPart.Levels) + place + 1);
                PackedLot lot = loaded.Pack.Levels[place];
                PresentationLevel graded = grades.File.Levels[place];
                var peakPar = new PeakPar(graded.Grade.Plan.PeakPar.TryGet(out CapacityCount par) ? par : throw Fault(part));
                var listing = new LevelListing(new LevelRef(_index.Pack, graded.Level, graded.Fingerprint), _index.Version, graded.Grade);
                entries.Add(CatalogueEntry.ForListed(number, lot.Slot, lot.Lot, peakPar, listing));
            }

            return ReadOnlyArray.CopyOf(entries);
        }

        private InvalidOperationException Fault(PackPart part) =>
            new("Part " + part.ToString() + " of the pack " + _index.Pack.Value + " does not load.");

        private sealed class LoadedPart
        {
            public LoadedPart(PackPart part, ReadOnlyArray<CatalogueEntry> entries)
            {
                Part = part;
                Entries = entries;
            }

            public PackPart Part { get; }

            public ReadOnlyArray<CatalogueEntry> Entries { get; }
        }
    }
}
