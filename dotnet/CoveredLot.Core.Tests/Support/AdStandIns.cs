using System;
using System.Collections.Generic;
using CoveredLot.Core.Ads;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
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

        /// <summary>How often the game asked for one ahead of time.</summary>
        public int Wanted { get; private set; }

        public void LoadOne() => Wanted++;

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

    /// <summary>The ads that a player chooses to watch, as a test sets them: whether one is loaded, and how and when it ends.</summary>
    internal sealed class ScriptedRewardedAds : IRewardedAds
    {
        private Action<RewardedAdEnd> _ended = _ => { };

        public bool IsLoaded { get; set; } = true;

        /// <summary>How often the game had an ad shown.</summary>
        public int Shown { get; private set; }

        /// <summary>How often the game asked for one ahead of time.</summary>
        public int Wanted { get; private set; }

        public void LoadOne() => Wanted++;

        public void Show(Action<RewardedAdEnd> ended)
        {
            Shown++;
            _ended = ended;
        }

        /// <summary>The ad that covers the game ends so.</summary>
        public void End(RewardedAdEnd how) => _ended(how);
    }

    /// <summary>The fail card's ad for a navigator whose ads are watched to their reward as they begin (<see cref="AdsWatchedAtOnce"/>).</summary>
    internal static class AdsOnTheFailCard
    {
        /// <summary>Presses the card's ad. Returns whether the attempt goes on.</summary>
        public static bool WatchTheAdToItsReward(this Navigator navigator)
        {
            var told = new List<bool>();
            navigator.WatchTheAd(told.Add);
            return Assert.Single(told);
        }
    }
}
