using System;
using CoveredLot.Core.Catalogue;
using PuzzleClient;
using PuzzleMeta;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// What a phone has of its player (docs/play-games.md): their progress, with the shares of their phones as this one last knew
    /// them, the gold they see, and what they paid for gold here. Nobody counts the phone's own share while they play: it is what
    /// their gold is beyond what the progress has paid and the other phones have added. Immutable.
    /// </summary>
    public sealed class PhoneProgress
    {
        private readonly Gold _gold;
        private readonly Money _paidForGold;
        private readonly AdEntitlement _ads;
        private readonly PackIndex _shipped;

        /// <param name="known">The progress, with the shares as they were when the phone last sent its own or took the others' in.</param>
        /// <param name="gold">The gold the player sees.</param>
        /// <param name="paidForGold">The base prices of the gold bought on the phone.</param>
        /// <param name="ads">Whether what the phone has added up has removed the ads by itself.</param>
        /// <param name="shipped">The campaign as the phone's game ships it, by which its levels pay.</param>
        public PhoneProgress(ProgressCopy known, Gold gold, Money paidForGold, AdEntitlement ads, PackIndex shipped)
        {
            Known = known;
            _gold = gold;
            _paidForGold = paidForGold;
            _ads = ads;
            _shipped = shipped;
        }

        /// <summary>The progress, with the shares as the phone last knew them.</summary>
        public ProgressCopy Known { get; }

        /// <summary>The copy as the phone sends it under this name, with its own share as it is now.</summary>
        public ProgressCopy CopyOf(PhoneId phone) => WithShare(Known, phone, Added(phone));

        /// <summary>
        /// Whether the copy knows more of the phone than it does itself: then the phone has lost what it last sent, as where an
        /// older save came back to it.
        /// </summary>
        public bool IsBehind(ProgressCopy copy, PhoneId phone) =>
            copy.Phones.Of(phone).TryGet(out PhoneShare? theirs) && !(Known.Phones.Of(phone).TryGet(out PhoneShare? own) && own.Turn >= theirs.Turn);

        /// <summary>
        /// What the phone and a copy it has had no part in come to. The player has at least the gold they saw here, and at least
        /// what the copy came to: what they bought here is added, and what they had spent here before counts no more, as the copy
        /// would have to pay for it.
        /// </summary>
        public ProgressCopy JoinedAnew(ProgressCopy copy, PhoneId phone)
        {
            ProgressCopy joined = Known.JoinedWith(copy);
            long withoutThisPhone = joined.PaidBy(_shipped).Value + joined.Phones.Without(phone).Gold.Value;
            long added = Math.Max(0, Math.Max(Added(phone).Value, _gold.Value - withoutThisPhone));

            return WithShare(joined, phone, new NetGold(added));
        }

        /// <summary>The phone before it takes another name: what it had added under this one is its own again.</summary>
        public PhoneProgress WithoutShareOf(PhoneId phone) => new(Known.WithPhones(Known.Phones.Without(phone)), _gold, _paidForGold, _ads, _shipped);

        /// <summary>What the player's gold is beyond what the progress has paid and the other phones have added: below 0 where more was spent here than bought.</summary>
        private NetGold Added(PhoneId phone) => new(_gold.Value - Known.PaidBy(_shipped).Value - Known.Phones.Without(phone).Gold.Value);

        private ProgressCopy WithShare(ProgressCopy copy, PhoneId phone, NetGold added)
        {
            var told = new NetGold(Math.Clamp(added.Value, -PhoneShare.MostOfEither, PhoneShare.MostOfEither));
            PhoneShare share = Known.Phones.Of(phone).TryGet(out PhoneShare? last)
                ? last.Now(told, _paidForGold, _ads)
                : new PhoneShare(phone, turn: 1, told, _paidForGold, _ads);

            return copy.WithPhones(copy.Phones.With(share));
        }
    }
}
