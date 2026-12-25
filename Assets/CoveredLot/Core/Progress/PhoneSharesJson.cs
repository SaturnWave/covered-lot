using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Shop;
using PuzzleClient;
using PuzzleCore.Json;
using PuzzleMeta;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// The shares of the player's phones in what the game keeps, the copy of their progress online and the save on the phone: an
    /// array with an object for each phone, in the ordinal order of their names:
    /// <c>{ "id": "0123456789abcdef0123456789abcdef", "turn": 4, "gold": -350, "spentCents": 597, "adsRemovedBySpend": true }</c>.
    /// "spentCents" is left out while nothing was paid, and "adsRemovedBySpend" is there, as true, or not at all.
    /// </summary>
    internal static class PhoneSharesJson
    {
        private const string IdMember = "id";
        private const string TurnMember = "turn";
        private const string GoldMember = "gold";
        private const string SpentCentsMember = "spentCents";
        private const string AdsRemovedBySpendMember = "adsRemovedBySpend";

        internal static JsonArray JsonOf(PhoneShares phones) => BookJson.ArrayOf(phones.All, JsonOf);

        /// <summary>The shares the member holds; null after reporting why they do not read.</summary>
        internal static PhoneShares? In(JsonFields root, string member, List<FileProblem> problems)
        {
            List<PhoneShare>? shares = AnswerFields.ObjectsOf(root, member, problems, ShareIn);
            if (shares == null)
            {
                return null;
            }

            PhoneShares phones = PhoneShares.Of(shares);
            if (shares.Count > PhoneShares.Most || !phones.All.SequenceEqual(shares))
            {
                root.Report(member, "are not the shares of at most a hundred phones, each once and in the order of their names");
                return null;
            }

            return phones;
        }

        private static JsonObject JsonOf(PhoneShare share)
        {
            var members = new List<JsonMember>
            {
                new(IdMember, new JsonString(share.Phone.Text)),
                new(TurnMember, new JsonInteger(share.Turn)),
                new(GoldMember, new JsonInteger(share.Gold.Value)),
            };
            if (share.Spent.MinorUnits > 0)
            {
                members.Add(new JsonMember(SpentCentsMember, new JsonInteger(share.Spent.MinorUnits)));
            }

            BookJson.AddMark(members, AdsRemovedBySpendMember, share.Ads == AdEntitlement.AdsRemovedBySpend);
            return new JsonObject(members);
        }

        private static PhoneShare? ShareIn(JsonFields share)
        {
            string? id = share.RequiredString(IdMember);
            long? turn = share.RequiredInteger(TurnMember, 1, int.MaxValue);
            long? gold = share.RequiredInteger(GoldMember, -PhoneShare.MostOfEither, PhoneShare.MostOfEither);
            long? cents = share.Optional(SpentCentsMember) == null ? 0 : share.RequiredInteger(SpentCentsMember, 1, PhoneShare.MostOfEither);
            bool? bySpend = AnswerFields.MarkIn(share, AdsRemovedBySpendMember, "is there without being true");
            share.RejectUnknownFields();
            if (id == null || turn == null || gold == null || cents == null || bySpend == null)
            {
                return null;
            }

            if (!PhoneId.Parse(id).TryGet(out PhoneId? phone))
            {
                share.Report(IdMember, "is no phone's name");
                return null;
            }

            return new PhoneShare(
                phone,
                (int)turn.Value,
                new NetGold(gold.Value),
                new Money(BasePrice.Nothing.Currency, cents.Value),
                bySpend.Value ? AdEntitlement.AdsRemovedBySpend : AdEntitlement.Standard);
        }
    }
}
