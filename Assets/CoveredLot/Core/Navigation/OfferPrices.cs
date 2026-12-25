using System;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleMeta;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>What a fail screen's options for gold cost: the gold, and what that is in money, which the card shows beside it (K24). Immutable.</summary>
    public sealed class OfferPrices
    {
        private readonly GoldPrice _spare;
        private readonly GoldPrice _rewind;

        /// <param name="inMoney">What a price in gold is in money: gold_not_sold while the store sells no gold or has not said for how much, as the card shows nothing then.</param>
        public OfferPrices(Func<Gold, RealMoneyLabel> inMoney)
        {
            _spare = new GoldPrice(TestGold.SparePrice, inMoney(TestGold.SparePrice));
            _rewind = new GoldPrice(TestGold.RewindPrice, inMoney(TestGold.RewindPrice));
        }

        /// <summary>The option's price; None for one that an ad pays for.</summary>
        public Option<GoldPrice> Of(PaidOption option) => option switch
        {
            PaidOption.SpareForGold => Option.Some(_spare),
            PaidOption.RewindForGold => Option.Some(_rewind),
            PaidOption.AdForSpare or PaidOption.AdForRewind => Option.None<GoldPrice>(),
            _ => throw new ArgumentOutOfRangeException(nameof(option), option, "Unknown paid option: the set is closed."),
        };
    }
}
