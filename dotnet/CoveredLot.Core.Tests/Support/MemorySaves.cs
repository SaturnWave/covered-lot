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

    /// <summary>The shipped catalogues of the forms, read from disk, with each form the navigator asked for, in order.</summary>
    internal sealed class RecordingCatalogues
    {
        public List<TestForm> Loaded { get; } = new();

        public CatalogueResult Load(TestForm form)
        {
            Loaded.Add(form);
            return LevelCatalogue.Load(new DiskLevelTexts(), form);
        }
    }
}
