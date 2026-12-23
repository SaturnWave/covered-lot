using System.Collections.Generic;
using CoveredLot.Core.Lives;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The phone's book of the lives in memory, with every book written, in order.</summary>
    internal sealed class MemoryLivesBooks : ILivesBooks
    {
        private Option<LivesBook> _kept;

        public List<LivesBook> Written { get; } = new();

        /// <summary>A phone that keeps the book of these members (<see cref="LivesBookJson"/>), such as <c>"held":6</c>.</summary>
        public static MemoryLivesBooks Keeping(string members)
        {
            string text = "{\"format\":\"covered-lot-lives\",\"formatVersion\":1," + members + "}";
            return new MemoryLivesBooks { _kept = Option.Some(Assert.IsType<FileLoadResult<LivesBook>.Loaded>(LivesBookJson.Read(text)).Value) };
        }

        public Option<LivesBook> Read() => _kept;

        public void Write(LivesBook book)
        {
            Written.Add(book);
            _kept = Option.Some(book);
        }
    }
}
