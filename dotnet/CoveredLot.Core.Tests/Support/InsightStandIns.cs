using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core.Insights;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The phone's book of the player's Insight in memory, with every book written, in order.</summary>
    internal sealed class MemoryInsightBooks : IInsightBooks
    {
        private Option<InsightBook> _kept;

        public List<InsightBook> Written { get; } = new();

        /// <summary>A phone whose player has been taught Insight, holds these charges and has lifted no cover.</summary>
        public static MemoryInsightBooks WithCharges(int charges) => Keeping("\"stock\":{\"charges\":" + charges.ToString(CultureInfo.InvariantCulture) + ",\"winsTowardNext\":0},\"covers\":[]");

        /// <summary>A phone that keeps the book of these members (<see cref="InsightBookJson"/>).</summary>
        public static MemoryInsightBooks Keeping(string members)
        {
            string text = "{\"format\":\"covered-lot-insight\",\"formatVersion\":1," + members + "}";
            return new MemoryInsightBooks { _kept = Option.Some(Assert.IsType<FileLoadResult<InsightBook>.Loaded>(InsightBookJson.Read(text)).Value) };
        }

        public Option<InsightBook> Read() => _kept;

        public void Write(InsightBook book)
        {
            Written.Add(book);
            _kept = Option.Some(book);
        }
    }
}
