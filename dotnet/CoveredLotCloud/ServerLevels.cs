using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using PuzzleCore.Validation;

namespace CoveredLotCloud
{
    /// <summary>
    /// The levels the module judges records against: each level a form of the greybox test lists, loaded from the texts
    /// the game ships by the game's own catalogue, with the par the game gives it. The engine's validator finds a record's
    /// level here by its pack id, its level id and its fingerprint. A form has no version but its first, so no board of it was
    /// ever replaced. The Example belongs to no pack, so a record of it names no level the module holds. Loaded once, before
    /// any record.
    /// </summary>
    public sealed class ServerLevels
    {
        private readonly Dictionary<LevelRef, PeakPar> _pars;

        private ServerLevels(LotReplayValidator validator, Dictionary<LevelRef, PeakPar> pars)
        {
            Validator = validator;
            _pars = pars;
        }

        /// <summary>The engine's replay validator over these levels.</summary>
        public LotReplayValidator Validator { get; }

        /// <summary>How many levels the module judges: every level both forms list.</summary>
        public int Count => _pars.Count;

        /// <summary>
        /// Loads both forms from the texts. Throws when a form does not load: the texts are built into the module, so a form
        /// that does not load is a broken build, which the tests catch, and the module must not judge with part of its levels.
        /// </summary>
        public static ServerLevels Load(ILevelTexts texts)
        {
            var packs = new List<LotPack>();
            var pars = new Dictionary<LevelRef, PeakPar>();
            foreach (TestForm form in TestForms.All)
            {
                PackId pack = TestForms.PackOf(form);
                if (!(LevelCatalogue.Load(texts, form) is CatalogueResult.Ready ready))
                {
                    throw new InvalidOperationException("The level texts of the pack " + pack.Value + " do not load.");
                }

                packs.Add(PackOf(pack, ready.Entries, pars));
            }

            return new ServerLevels(new LotReplayValidator(new PackedLotLevels(packs.ToArray())), pars);
        }

        /// <summary>The par of the level the reference names, when the module holds that level with that fingerprint.</summary>
        public Option<PeakPar> ParOf(LevelRef level) =>
            _pars.TryGetValue(level, out PeakPar par) ? Option.Some(par) : Option.None<PeakPar>();

        /// <summary>The pack of the form's listed levels, each by its id and slot; each level's par goes into <paramref name="pars"/>.</summary>
        private static LotPack PackOf(PackId pack, ReadOnlyArray<CatalogueEntry> entries, Dictionary<LevelRef, PeakPar> pars)
        {
            var levels = new List<PackedLot>();
            foreach (CatalogueEntry entry in entries)
            {
                if (entry.Listing.TryGet(out LevelListing? listing) && entry.Slot.TryGet(out LevelIndex slot))
                {
                    levels.Add(new PackedLot(listing.Reference.Level, slot, entry.Level));
                    pars.Add(listing.Reference, entry.PeakPar);
                }
            }

            return new LotPack(pack, Levels: ReadOnlyArray.CopyOf(levels), Retired: ReadOnlyArray.Empty<PackedLot>());
        }
    }
}
