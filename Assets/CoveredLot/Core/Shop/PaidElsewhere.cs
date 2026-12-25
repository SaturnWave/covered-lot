using System;
using PuzzleClient;
using PuzzleMeta;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What the player has paid for gold on their other phones, as the copy of their progress tells it (docs/play-games.md). It
    /// counts toward the price at which the ads go by themselves (K24), like what they pay here. The starter pack and Remove Ads
    /// are not in it: the store brings them to every phone, and each counts them itself. Immutable.
    /// </summary>
    public sealed class PaidElsewhere : IEquatable<PaidElsewhere>
    {
        internal PaidElsewhere(Money sum, AdEntitlement ads)
        {
            if (ads == AdEntitlement.AdsRemoved)
            {
                throw new ArgumentOutOfRangeException(nameof(ads), ads, "Remove Ads itself comes from the store, not from another phone.");
            }

            Sum = sum;
            Ads = ads;
        }

        /// <summary>Of a player whose phones were never linked, or who paid nothing on the others.</summary>
        public static PaidElsewhere Nothing { get; } = new(BasePrice.Nothing, AdEntitlement.Standard);

        /// <summary>The base prices of the gold bought there.</summary>
        public Money Sum { get; }

        /// <summary>Whether one of those phones has the ads removed by what was paid. That stays so whatever Remove Ads costs later.</summary>
        public AdEntitlement Ads { get; }

        public bool Equals(PaidElsewhere? other) => other is not null && Sum == other.Sum && Ads == other.Ads;

        public override bool Equals(object? obj) => Equals(obj as PaidElsewhere);

        public override int GetHashCode() => Sum.GetHashCode() ^ (int)Ads;
    }
}
