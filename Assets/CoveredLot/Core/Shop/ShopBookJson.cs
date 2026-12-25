using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleMeta;
using SharedClient;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What the phone keeps of the shop (<see cref="ShopBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-shop", "formatVersion": 1,
    ///   "skins": ["brick", "asphalt"], "skinInUse": "brick", "starterPack": "bought", "adsRemoved": false,
    ///   "adsRemovedBySpend": true, "spentCents": 698, "lastPurchase": 1798022400,
    ///   "adsRemovedElsewhere": true, "spentElsewhereCents": 499,
    ///   "grounds": ["cobble", "timber"], "prize": "timber",
    ///   "handedOut": ["a1b2", "c3d4"], "starterPackMissingSince": 1798022400, "removeAdsMissingSince": 1798022400
    /// }
    /// </code>
    /// The skins are those got for gold; every player's own and the starter pack's follow from the rest. "adsRemoved" says
    /// whether Remove Ads is the player's, and "adsRemovedBySpend" is there where they have spent its price instead.
    /// "spentCents", at base prices in US dollars, is there once they have spent something, and "lastPurchase", in seconds since
    /// 1970-01-01 UTC, once they have bought something on this phone. The two "elsewhere" say what they paid for gold on their
    /// other phones, and whether that has removed the ads on one of them. The grounds are the Daily Lot's, and the prize the one
    /// the player has not been shown yet. "handedOut" has the store's names for the purchases handed to the player last, the
    /// latest last, and the other two say since when the store's answers have lacked a product that is the player's. Each of
    /// these is left out while there is nothing to say. Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class ShopBookJson
    {
        public const string Format = "covered-lot-shop";
        public const int FormatVersion = 1;

        private const string SkinsMember = "skins";
        private const string SkinInUseMember = "skinInUse";
        private const string StarterPackMember = "starterPack";
        private const string AdsRemovedMember = "adsRemoved";
        private const string AdsRemovedBySpendMember = "adsRemovedBySpend";
        private const string SpentCentsMember = "spentCents";
        private const string LastPurchaseMember = "lastPurchase";
        private const string AdsRemovedElsewhereMember = "adsRemovedElsewhere";
        private const string SpentElsewhereCentsMember = "spentElsewhereCents";
        private const string GroundsMember = "grounds";
        private const string PrizeMember = "prize";
        private const string HandedOutMember = "handedOut";
        private const string StarterPackMissingMember = "starterPackMissingSince";
        private const string RemoveAdsMissingMember = "removeAdsMissingSince";

        private static readonly ReadOnlyArray<StarterPackMark> Marks = ReadOnlyArray.Of(StarterPackMark.NotSeen, StarterPackMark.Seen, StarterPackMark.Bought);

        public static string Write(ShopBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(SkinsMember, SkinNames.JsonOf(book.Bought)));
            members.Add(new JsonMember(SkinInUseMember, new JsonString(SkinNames.Of(book.InUse))));
            members.Add(new JsonMember(StarterPackMember, new JsonString(NameOf(book.StarterPack))));
            AddSpending(members, book.Spending);
            if (book.Earned.Count > 0)
            {
                members.Add(new JsonMember(GroundsMember, SkinNames.JsonOf(book.Earned)));
            }

            if (book.Prize.TryGet(out LotSkin prize))
            {
                members.Add(new JsonMember(PrizeMember, new JsonString(SkinNames.Of(prize))));
            }

            AddNotes(members, book.Notes);
            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<ShopBook> Read(string text) => BookJson.Read<ShopBook>(text, Format, FormatVersion, BookOf);

        private static void AddSpending(List<JsonMember> members, Spending spending)
        {
            members.Add(new JsonMember(AdsRemovedMember, spending.AdsHere == AdEntitlement.AdsRemoved ? JsonBoolean.True : JsonBoolean.False));
            BookJson.AddMark(members, AdsRemovedBySpendMember, spending.AdsHere == AdEntitlement.AdsRemovedBySpend);
            AddCents(members, SpentCentsMember, spending.Sum);
            AddMoment(members, LastPurchaseMember, spending.LastPurchase);
            BookJson.AddMark(members, AdsRemovedElsewhereMember, spending.Elsewhere.Ads == AdEntitlement.AdsRemovedBySpend);
            AddCents(members, SpentElsewhereCentsMember, spending.Elsewhere.Sum);
        }

        private static void AddCents(List<JsonMember> members, string member, Money sum)
        {
            if (sum.MinorUnits > 0)
            {
                members.Add(new JsonMember(member, new JsonInteger(sum.MinorUnits)));
            }
        }

        private static void AddNotes(List<JsonMember> members, StoreNotes notes)
        {
            if (notes.HandedOut.Count > 0)
            {
                members.Add(new JsonMember(HandedOutMember, BookJson.ArrayOf(notes.HandedOut, purchase => new JsonString(purchase.Text))));
            }

            AddMoment(members, StarterPackMissingMember, notes.StarterPackMissingSince);
            AddMoment(members, RemoveAdsMissingMember, notes.RemoveAdsMissingSince);
        }

        private static void AddMoment(List<JsonMember> members, string member, Option<UtcInstant> moment)
        {
            if (moment.TryGet(out UtcInstant at))
            {
                members.Add(new JsonMember(member, new JsonInteger(at.UnixSeconds)));
            }
        }

        private static string NameOf(StarterPackMark mark) => mark switch
        {
            StarterPackMark.NotSeen => "not-seen",
            StarterPackMark.Seen => "seen",
            StarterPackMark.Bought => "bought",
            _ => throw new ArgumentOutOfRangeException(nameof(mark), mark, "The book has no name for this mark."),
        };

        private static ShopBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            Option<ReadOnlyArray<LotSkin>> bought = SkinNames.In(root, SkinsMember, ShopGold.IsForGold, "are not skins that gold buys, each once");
            Option<ReadOnlyArray<LotSkin>> earned = root.Optional(GroundsMember) == null
                ? Option.Some(ReadOnlyArray.Empty<LotSkin>())
                : SkinNames.In(root, GroundsMember, skin => DailyReward.Of(skin).HasValue, "are not grounds the Daily Lot gives, each once");
            bool prizeRead = AnswerFields.OptionalNamedIn(root, PrizeMember, SkinNames.Named, "is no skin", out Option<LotSkin> prize);
            Option<LotSkin> inUse = AnswerFields.NamedIn(root, SkinInUseMember, SkinNames.Named, "is no skin");
            Option<StarterPackMark> starterPack = AnswerFields.NamedIn(root, StarterPackMember, MarkNamed, "is no mark of the starter pack");
            Option<Spending> spending = SpendingIn(root);
            Option<StoreNotes> notes = NotesIn(root);
            if (!bought.TryGet(out ReadOnlyArray<LotSkin> skins) || !earned.TryGet(out ReadOnlyArray<LotSkin> grounds) || !prizeRead
                || !inUse.TryGet(out LotSkin skin) || !starterPack.TryGet(out StarterPackMark mark) || !spending.TryGet(out Spending? spent)
                || !notes.TryGet(out StoreNotes? noted) || !MissingIsTheirs(root, noted, mark, spent))
            {
                return null;
            }

            if (prize.TryGet(out LotSkin given) && !grounds.Contains(given))
            {
                root.Report(PrizeMember, "is no ground of the player's");
                return null;
            }

            ShopBook book = new(skins, grounds, prize, LotSkin.Concrete, mark, spent, noted);
            if (!book.Has(skin))
            {
                root.Report(SkinInUseMember, "is no skin of the player's");
                return null;
            }

            return book.WithInUse(skin);
        }

        private static Option<StarterPackMark> MarkNamed(string name) => WireNames.Named(Marks, NameOf, name);

        /// <summary>What the player has spent, and what it did to the ads; None after reporting why it does not read.</summary>
        private static Option<Spending> SpendingIn(JsonFields root)
        {
            bool? owned = AnswerFields.BooleanIn(root, AdsRemovedMember);
            bool? bySpend = AnswerFields.MarkIn(root, AdsRemovedBySpendMember, "is there without being true");
            long? cents = CentsIn(root, SpentCentsMember);
            bool lastReads = BookJson.OptionalMomentIn(root, LastPurchaseMember, out Option<UtcInstant> last);
            bool? elsewhereRemoved = AnswerFields.MarkIn(root, AdsRemovedElsewhereMember, "is there without being true");
            long? centsElsewhere = CentsIn(root, SpentElsewhereCentsMember);
            if (owned == null || bySpend == null || cents == null || !lastReads || elsewhereRemoved == null || centsElsewhere == null)
            {
                return Option.None<Spending>();
            }

            if (bySpend.Value && (owned.Value || (cents == 0 && centsElsewhere == 0)))
            {
                root.Report(AdsRemovedBySpendMember, "is there with Remove Ads the player's own, or with nothing spent");
                return Option.None<Spending>();
            }

            AdEntitlement ads = owned.Value ? AdEntitlement.AdsRemoved : bySpend.Value ? AdEntitlement.AdsRemovedBySpend : AdEntitlement.Standard;
            var elsewhere = new PaidElsewhere(Dollars(centsElsewhere.Value), elsewhereRemoved.Value ? AdEntitlement.AdsRemovedBySpend : AdEntitlement.Standard);
            return Option.Some(new Spending(Dollars(cents.Value), last, ads, elsewhere));
        }

        /// <summary>The cents the member holds, 0 where it is left out; null after reporting why they do not read.</summary>
        private static long? CentsIn(JsonFields root, string member) => root.Optional(member) == null ? 0 : root.RequiredInteger(member, 1, long.MaxValue / 2);

        private static Money Dollars(long cents) => new(BasePrice.Nothing.Currency, cents);

        /// <summary>What the phone noted of the store; None after reporting why it does not read.</summary>
        private static Option<StoreNotes> NotesIn(JsonFields root)
        {
            Option<ReadOnlyArray<PurchaseId>> handedOut = HandedOutIn(root);
            bool packReads = BookJson.OptionalMomentIn(root, StarterPackMissingMember, out Option<UtcInstant> packMissing);
            bool adsRead = BookJson.OptionalMomentIn(root, RemoveAdsMissingMember, out Option<UtcInstant> adsMissing);
            return handedOut.TryGet(out ReadOnlyArray<PurchaseId> purchases) && packReads && adsRead
                ? Option.Some(new StoreNotes(purchases, packMissing, adsMissing))
                : Option.None<StoreNotes>();
        }

        /// <summary>The purchases handed out last; None after reporting why they do not read.</summary>
        private static Option<ReadOnlyArray<PurchaseId>> HandedOutIn(JsonFields root)
        {
            if (root.Optional(HandedOutMember) == null)
            {
                return Option.Some(ReadOnlyArray.Empty<PurchaseId>());
            }

            JsonArray? names = root.RequiredArray(HandedOutMember);
            if (names == null)
            {
                return Option.None<ReadOnlyArray<PurchaseId>>();
            }

            List<PurchaseId> purchases = names.Items.OfType<JsonString>().Where(name => name.Value.Length > 0).Select(name => new PurchaseId(name.Value)).Distinct().ToList();
            if (purchases.Count == 0 || purchases.Count != names.Items.Count || purchases.Count > StoreNotes.MostHandedOut)
            {
                root.Report(HandedOutMember, "are not the names of the purchases handed out last, each once");
                return Option.None<ReadOnlyArray<PurchaseId>>();
            }

            return Option.Some(ReadOnlyArray.CopyOf(purchases));
        }

        /// <summary>Whether what the store is noted to lack is the player's; false after reporting what is not.</summary>
        private static bool MissingIsTheirs(JsonFields root, StoreNotes notes, StarterPackMark starterPack, Spending spending)
        {
            bool packIsTheirs = starterPack == StarterPackMark.Bought || !notes.StarterPackMissingSince.HasValue;
            bool adsAreTheirs = spending.Ads == AdEntitlement.AdsRemoved || !notes.RemoveAdsMissingSince.HasValue;
            if (!packIsTheirs)
            {
                root.Report(StarterPackMissingMember, "is there without the pack being the player's");
            }

            if (!adsAreTheirs)
            {
                root.Report(RemoveAdsMissingMember, "is there without Remove Ads being the player's");
            }

            return packIsTheirs && adsAreTheirs;
        }
    }
}
