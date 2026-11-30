using System.Collections.Generic;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>A save kept in memory, a test-only ITestSaves, with every save written in order.</summary>
    internal sealed class MemorySaves : ITestSaves
    {
        private Option<TestSave> _kept;

        /// <summary>An install without a save, as at the first launch.</summary>
        public MemorySaves()
        {
        }

        /// <summary>An install that keeps this save.</summary>
        public MemorySaves(TestSave kept) => _kept = Option.Some(kept);

        public List<TestSave> Written { get; } = new List<TestSave>();

        public Option<TestSave> Read() => _kept;

        public void Write(TestSave save)
        {
            Written.Add(save);
            _kept = Option.Some(save);
        }
    }
}
