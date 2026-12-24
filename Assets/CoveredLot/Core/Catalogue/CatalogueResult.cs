using PuzzleCore;

namespace CoveredLot.Core.Catalogue
{
    /// <summary>What loading the catalogue gave: its entries, or the problems that stopped it. All or nothing. Closed.</summary>
    public abstract class CatalogueResult
    {
        private CatalogueResult()
        {
        }

        /// <summary>Every level loaded: the Example first, then Level 1 to N in the presentation file's order.</summary>
        public sealed class Ready : CatalogueResult
        {
            internal Ready(ReadOnlyArray<CatalogueEntry> entries) => Entries = entries;

            public ReadOnlyArray<CatalogueEntry> Entries { get; }
        }

        /// <summary>A pack in parts, too large to load as a whole: the Example first, then its levels, each of which loads once it is asked for.</summary>
        public sealed class InParts : CatalogueResult
        {
            internal InParts(LevelEntries entries) => Entries = entries;

            public LevelEntries Entries { get; }
        }

        /// <summary>
        /// At least one source has a problem: the first problem of each such source, the presentation file's or the index's
        /// first, then the Example's, then those of the listed levels in the file's order. Never empty.
        /// </summary>
        public sealed class Broken : CatalogueResult
        {
            internal Broken(ReadOnlyArray<CatalogueProblem> problems) => Problems = problems;

            public ReadOnlyArray<CatalogueProblem> Problems { get; }
        }
    }
}
