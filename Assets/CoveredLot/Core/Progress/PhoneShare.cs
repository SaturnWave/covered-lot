using System;
using PuzzleClient;
using PuzzleMeta;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// What one of the player's phones has added to their gold, and what was paid on it with money, beside what their progress
    /// has paid them, which all the phones tell of together (<see cref="ProgressCopy.GoldBy"/>). Only the phone itself changes its
    /// share, and it counts the changes. Immutable.
    /// </summary>
    public sealed class PhoneShare : IEquatable<PhoneShare>
    {
        /// <summary>The most gold, added or taken, and the most cents a share tells of: more than a player could come to, and a hundred phones of so much still add up.</summary>
        internal const long MostOfEither = 2_000_000_000;

        internal PhoneShare(PhoneId phone, int turn, NetGold gold, Money spent, AdEntitlement ads)
        {
            if (turn < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(turn), turn, "A phone counts its changes from 1.");
            }

            if (ads == AdEntitlement.AdsRemoved)
            {
                throw new ArgumentOutOfRangeException(nameof(ads), ads, "Remove Ads itself comes back from the store, not from another phone.");
            }

            Phone = phone;
            Turn = turn;
            Gold = gold;
            Spent = spent;
            Ads = ads;
        }

        public PhoneId Phone { get; }

        /// <summary>How often the phone has changed its share.</summary>
        public int Turn { get; }

        /// <summary>The gold bought on the phone, less the gold spent on it and what refunds took back.</summary>
        public NetGold Gold { get; }

        /// <summary>
        /// The base prices of the gold bought on the phone. Those of the starter pack and of Remove Ads are not among them: the
        /// store brings both back on every phone, and each counts them itself.
        /// </summary>
        public Money Spent { get; }

        /// <summary>Whether what was paid on the phone has removed the ads by itself (K24): once it has, it stays so, whatever Remove Ads costs later.</summary>
        public AdEntitlement Ads { get; }

        /// <summary>The share once the phone has added so much gold and paid so much: this one while that is what it says, and else the phone's next.</summary>
        internal PhoneShare Now(NetGold gold, Money spent, AdEntitlement ads) =>
            gold == Gold && spent == Spent && ads == Ads ? this : new PhoneShare(Phone, Turn + 1, gold, spent, ads);

        /// <summary>
        /// Of two shares of one phone the later. A phone never sends two with one turn; should there be two all the same, the
        /// one with more gold counts, then the one with more spent, so that it never matters which of them came first.
        /// </summary>
        internal static PhoneShare LaterOf(PhoneShare one, PhoneShare other)
        {
            int order = one.Turn.CompareTo(other.Turn);
            order = order != 0 ? order : one.Gold.Value.CompareTo(other.Gold.Value);
            order = order != 0 ? order : one.Spent.MinorUnits.CompareTo(other.Spent.MinorUnits);
            order = order != 0 ? order : ((int)one.Ads).CompareTo((int)other.Ads);
            return order >= 0 ? one : other;
        }

        public bool Equals(PhoneShare? other) =>
            other is not null && Phone.Equals(other.Phone) && Turn == other.Turn && Gold == other.Gold && Spent == other.Spent && Ads == other.Ads;

        public override bool Equals(object? obj) => Equals(obj as PhoneShare);

        public override int GetHashCode() => Phone.GetHashCode() ^ Turn ^ Gold.GetHashCode();
    }
}
