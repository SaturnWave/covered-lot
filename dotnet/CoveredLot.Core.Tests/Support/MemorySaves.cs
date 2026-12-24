using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>A save kept in memory, a test-only ITestSaves, with every save written in order.</summary>
    internal sealed class MemorySaves : ITestSaves
    {
        private Option<TestSave> _kept;

        public MemorySaves()
        {
        }

        public MemorySaves(TestSave kept) => _kept = Option.Some(kept);

        public List<TestSave> Written { get; } = new();

        public Option<TestSave> Read() => _kept;

        public void Write(TestSave save)
        {
            Written.Add(save);
            _kept = Option.Some(save);
        }
    }

    /// <summary>The shipped catalogues, read from disk, with each pack the navigator asked for, in order.</summary>
    internal sealed class RecordingCatalogues
    {
        public List<ShippedPack> Loaded { get; } = new();

        public CatalogueResult Load(ShippedPack pack)
        {
            Loaded.Add(pack);
            return LevelCatalogue.Load(new DiskLevelTexts(), pack);
        }
    }
}
