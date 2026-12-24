using System;
using System.Collections.Generic;
using CoveredLot.Core.Ads;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The phone's book of the ads between levels in memory, with every book written, in order.</summary>
    internal sealed class MemoryAdBooks : IAdBooks
    {
        private Option<AdBook> _kept;

        public List<AdBook> Written { get; } = new();

        /// <summary>A phone that keeps the book of these members (<see cref="AdBookJson"/>), such as <c>"firstLaunch":1797768000</c>.</summary>
        public static MemoryAdBooks Keeping(string members)
        {
            string text = "{\"format\":\"covered-lot-ads\",\"formatVersion\":1," + members + "}";
            return new MemoryAdBooks { _kept = Option.Some(Assert.IsType<FileLoadResult<AdBook>.Loaded>(AdBookJson.Read(text)).Value) };
        }

        public Option<AdBook> Read() => _kept;

        public void Write(AdBook book)
        {
            Written.Add(book);
            _kept = Option.Some(book);
        }
    }

    /// <summary>The ads between levels as a test sets them: whether one is loaded, whether it opens, and when it closes.</summary>
    internal sealed class ScriptedAds : IAdsBetweenLevels
    {
        private Action _closed = () => { };

        public bool IsLoaded { get; set; } = true;

        /// <summary>Whether an ad opens once it is shown. One that does not only tells that the game shows.</summary>
        public bool Opens { get; set; } = true;

        /// <summary>How often the game had an ad shown.</summary>
        public int Shown { get; private set; }

        public void Show(Action opened, Action closed)
        {
            Shown++;
            if (Opens)
            {
                _closed = closed;
                opened();
            }
            else
            {
                closed();
            }
        }

        /// <summary>The player closes the ad that covers the game.</summary>
        public void Close() => _closed();
    }
}
