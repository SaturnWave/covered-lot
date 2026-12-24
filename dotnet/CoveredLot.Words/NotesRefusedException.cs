using System;
using System.Collections.Generic;

namespace CoveredLot.Words
{
    /// <summary>The notes do not read, or do not fit the game's texts.</summary>
    public sealed class NotesRefusedException : Exception
    {
        public NotesRefusedException(IReadOnlyList<string> problems)
            : base(string.Join("; ", problems)) => Problems = problems;

        /// <summary>Each problem found, in a line of its own.</summary>
        public IReadOnlyList<string> Problems { get; }
    }
}
