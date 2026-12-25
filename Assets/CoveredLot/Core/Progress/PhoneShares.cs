using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Shop;
using PuzzleClient;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Progress
{
    /// <summary>The shares of the player's phones, one of each, in the ordinal order of their names. Immutable.</summary>
    public sealed class PhoneShares
    {
        /// <summary>The most phones a copy is kept for. Every installation that is linked counts as one.</summary>
        public const int Most = 100;

        private PhoneShares(ReadOnlyArray<PhoneShare> all) => All = all;

        /// <summary>The shares of a player none of whose phones was ever linked.</summary>
        public static PhoneShares None { get; } = new(ReadOnlyArray.Empty<PhoneShare>());

        public ReadOnlyArray<PhoneShare> All { get; }

        /// <summary>Whether they are no more than a copy is kept for. A phone that would make them more sends nothing and takes nothing in.</summary>
        internal bool AreFewEnough => All.Count <= Most;

        /// <summary>What all the phones together have added to the player's gold.</summary>
        public NetGold Gold => new(All.Sum(share => share.Gold.Value));

        /// <summary>What was paid for gold on all the phones together, and whether on one of them that has removed the ads.</summary>
        internal PaidElsewhere Paid => new(
            new Money(BasePrice.Nothing.Currency, All.Sum(share => share.Spent.MinorUnits)),
            All.Any(share => share.Ads == AdEntitlement.AdsRemovedBySpend) ? AdEntitlement.AdsRemovedBySpend : AdEntitlement.Standard);

        /// <summary>The phone's share; None while it has none here.</summary>
        public Option<PhoneShare> Of(PhoneId phone)
        {
            foreach (PhoneShare share in All)
            {
                if (share.Phone.Equals(phone))
                {
                    return Option.Some(share);
                }
            }

            return Option.None<PhoneShare>();
        }

        /// <summary>The shares given, in their order; where two are of one phone, the later one.</summary>
        internal static PhoneShares Of(IEnumerable<PhoneShare> shares) => new(ReadOnlyArray.CopyOf(
            shares.GroupBy(share => share.Phone)
                .Select(ofOne => ofOne.Aggregate(PhoneShare.LaterOf))
                .OrderBy(share => share.Phone.Text, StringComparer.Ordinal)));

        /// <summary>These shares without the phone's own.</summary>
        internal PhoneShares Without(PhoneId phone) => new(ReadOnlyArray.CopyOf(All.Where(share => !share.Phone.Equals(phone))));

        /// <summary>These shares with this one, in place of its phone's before.</summary>
        internal PhoneShares With(PhoneShare share) => Of(Without(share.Phone).All.Append(share));

        /// <summary>The later share of each phone that either has.</summary>
        internal PhoneShares JoinedWith(PhoneShares other) => Of(All.Concat(other.All));
    }
}
