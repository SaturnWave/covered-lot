using System.Collections.Generic;
using CoveredLot.Core.Tags;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The phone's book of the kinds of tags the player knows in memory, with every book written, in order.</summary>
    internal sealed class MemoryTagBooks : ITagBooks
    {
        private Option<TagBook> _kept;

        public List<TagBook> Written { get; } = new();

        public Option<TagBook> Read() => _kept;

        public void Write(TagBook book)
        {
            Written.Add(book);
            _kept = Option.Some(book);
        }
    }
}
