using System.Collections.Generic;
using CoveredLot.Core.Saves;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The save of the campaign kept in memory, a test-only ICampaignFile, with every text written and every one put aside, in order.</summary>
    internal sealed class MemoryCampaignFile : ICampaignFile
    {
        private Option<string> _kept;

        public MemoryCampaignFile()
        {
        }

        public MemoryCampaignFile(string kept) => _kept = Option.Some(kept);

        public List<string> Written { get; } = new();

        public List<(string Text, string Why)> OutOfTheWay { get; } = new();

        public Option<string> Read() => _kept;

        public void Write(string text)
        {
            Written.Add(text);
            _kept = Option.Some(text);
        }

        public void PutAside(string why)
        {
            OutOfTheWay.Add((_kept.Or(string.Empty), why));
            _kept = Option.None<string>();
        }
    }
}
