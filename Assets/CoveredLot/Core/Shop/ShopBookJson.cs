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
    ///   "grounds": ["cobble", "timber"], "prize": "timber",
    ///   "handedOut": ["a1b2", "c3d4"], "starterPackMissingSince": 1798022400, "removeAdsMissingSince": 1798022400
    /// }
    /// </code>
    /// The skins are those got for gold; every player's own and the starter pack's follow from the rest. "adsRemoved" says
    /// whether Remove Ads is the player's, and "adsRemovedBySpend" is there where they have spent its price instead.
    /// "spentCents", at base prices in US dollars, is there once they have spent something, and "lastPurchase", in seconds since
    /// 1970-01-01 UTC, once they have bought something on this phone. The grounds are the Daily Lot's, and the prize the one the
    /// player has not been shown yet. "handedOut" has the store's names for the purchases handed to the player last, the latest
    /// last, and the other two say since when the store's answers have lacked a product that is the player's. Each of these is
    /// left out while there is nothing to say. Reading is strict: a text that holds anything else is no book.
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
        private const string GroundsMember = "grounds";
        private const string PrizeMember = "prize";
        private const string HandedOutMember = "handedOut";
        private const string StarterPackMissingMember = "starterPackMissingSince";
        private const string RemoveAdsMissingMember = "removeAdsMissingSince";

        private static readonly ReadOnlyArray<LotSkin> Skins = ReadOnlyArray.Of(
            LotSkin.Concrete, LotSkin.Slate, LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick,
            LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass);

        private static readonly ReadOnlyArray<StarterPackMark> Marks = ReadOnlyArray.Of(StarterPackMark.NotSeen, StarterPackMark.Seen, StarterPackMark.Bought);

        public static string Write(ShopBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(SkinsMember, NamesOf(book.Bought)));
            members.Add(new JsonMember(SkinInUseMember, new JsonString(NameOf(book.InUse))));
            members.Add(new JsonMember(StarterPackMember, new JsonString(NameOf(book.StarterPack))));
            AddSpending(members, book.Spending);
            if (book.Earned.Count > 0)
            {
                members.Add(new JsonMember(GroundsMember, NamesOf(book.Earned)));
            }

            if (book.Prize.TryGet(out LotSkin prize))
            {
                members.Add(new JsonMember(PrizeMember, new JsonString(NameOf(prize))));
            }

            AddNotes(members, book.Notes);
            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<ShopBook> Read(string text) => BookJson.Read<ShopBook>(text, Format, FormatVersion, BookOf);

        private static JsonArray NamesOf(ReadOnlyArray<LotSkin> skins) => BookJson.ArrayOf(skins, skin => new JsonString(NameOf(skin)));

        private static void AddSpending(List<JsonMember> members, Spending spending)
        {
            members.Add(new JsonMember(AdsRemovedMember, spending.Ads == AdEntitlement.AdsRemoved ? JsonBoolean.True : JsonBoolean.False));
            if (spending.Ads == AdEntitlement.AdsRemovedBySpend)
            {
                members.Add(new JsonMember(AdsRemovedBySpendMember, JsonBoolean.True));
            }

            if (spending.Sum.MinorUnits > 0)
            {
                members.Add(new JsonMember(SpentCentsMember, new JsonInteger(spending.Sum.MinorUnits)));
            }

            AddMoment(members, LastPurchaseMember, spending.LastPurchase);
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

        private static string NameOf(LotSkin skin) => skin switch
        {
            LotSkin.Concrete => "concrete",
            LotSkin.Slate => "slate",
            LotSkin.Asphalt => "asphalt",
            LotSkin.Sandstone => "sandstone",
            LotSkin.Brick => "brick",
            LotSkin.Cobble => "cobble",
            LotSkin.Timber => "timber",
            LotSkin.Marble => "marble",
            LotSkin.Brass => "brass",
            _ => throw new ArgumentOutOfRangeException(nameof(skin), skin, "The book has no name for this skin."),
        };

        private static string NameOf(StarterPackMark mark) => mark switch
        {
            StarterPackMark.NotSeen => "not-seen",
            StarterPackMark.Seen => "seen",
            StarterPackMark.Bought => "bought",
            _ => throw new ArgumentOutOfRangeException(nameof(mark), mark, "The book has no name for this mark."),
        };

        private static ShopBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            Option<ReadOnlyArray<LotSkin>> bought = SkinsIn(root, SkinsMember, ShopGold.IsForGold, "are not skins that gold buys, each once");
            Option<ReadOnlyArray<LotSkin>> earned = root.Optional(GroundsMember) == null
                ? Option.Some(ReadOnlyArray.Empty<LotSkin>())
                : SkinsIn(root, GroundsMember, skin => DailyReward.Of(skin).HasValue, "are not grounds the Daily Lot gives, each once");
            bool prizeRead = AnswerFields.OptionalNamedIn(root, PrizeMember, SkinNamed, "is no skin", out Option<LotSkin> prize);
            Option<LotSkin> inUse = AnswerFields.NamedIn(root, SkinInUseMember, SkinNamed, "is no skin");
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

        private static Option<LotSkin> SkinNamed(string name) => WireNames.Named(Skins, NameOf, name);

        private static Option<StarterPackMark> MarkNamed(string name) => WireNames.Named(Marks, NameOf, name);

        /// <summary>What the player has spent, and what it did to the ads; None after reporting why it does not read.</summary>
        private static Option<Spending> SpendingIn(JsonFields root)
        {
            bool? owned = AnswerFields.BooleanIn(root, AdsRemovedMember);
            bool? bySpend = AnswerFields.MarkIn(root, AdsRemovedBySpendMember, "is there without being true");
            bool hasSpent = root.Optional(SpentCentsMember) != null;
            long? cents = hasSpent ? root.RequiredInteger(SpentCentsMember, 1, long.MaxValue) : 0;
            bool lastReads = BookJson.OptionalMomentIn(root, LastPurchaseMember, out Option<UtcInstant> last);
            if (owned == null || bySpend == null || cents == null || !lastReads)
            {
                return Option.None<Spending>();
            }

            if (bySpend.Value && (owned.Value || !hasSpent))
            {
                root.Report(AdsRemovedBySpendMember, "is there with Remove Ads the player's own, or with nothing spent");
                return Option.None<Spending>();
            }

            AdEntitlement ads = owned.Value ? AdEntitlement.AdsRemoved : bySpend.Value ? AdEntitlement.AdsRemovedBySpend : AdEntitlement.Standard;
            return Option.Some(new Spending(new Money(BasePrice.Nothing.Currency, cents.Value), last, ads));
        }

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

        /// <summary>The member's skins, each one of a kind and there once; None after reporting why they do not read.</summary>
        private static Option<ReadOnlyArray<LotSkin>> SkinsIn(JsonFields root, string member, Func<LotSkin, bool> isOfTheKind, string problem)
        {
            JsonArray? names = root.RequiredArray(member);
            if (names == null)
            {
                return Option.None<ReadOnlyArray<LotSkin>>();
            }

            var skins = new List<LotSkin>(names.Items.Count);
            foreach (JsonValue item in names.Items)
            {
                if (!(item is JsonString name) || !SkinNamed(name.Value).TryGet(out LotSkin skin) || !isOfTheKind(skin) || skins.Contains(skin))
                {
                    root.Report(member, problem);
                    return Option.None<ReadOnlyArray<LotSkin>>();
                }

                skins.Add(skin);
            }

            return Option.Some(ReadOnlyArray.CopyOf(skins));
        }
    }
}
