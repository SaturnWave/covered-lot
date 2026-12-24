using System;
using System.Collections.Generic;

namespace CoveredLot.Words
{
    /// <summary>A translation can't become the game's table for its language yet.</summary>
    public sealed class TranslationRefusedException : Exception
    {
        public TranslationRefusedException(IReadOnlyList<string> problems)
            : base(string.Join("; ", problems)) => Problems = problems;

        /// <summary>Each problem found, in a line of its own.</summary>
        public IReadOnlyList<string> Problems { get; }
    }
}
