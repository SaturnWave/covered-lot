using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What the phone keeps of the shop (<see cref="ShopBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-shop", "formatVersion": 1,
    ///   "skins": ["brick", "asphalt"], "skinInUse": "brick", "starterPack": "seen", "adsRemoved": false,
    ///   "grounds": ["cobble", "timber"], "prize": "timber"
    /// }
    /// </code>
    /// The skins are those got for gold; every player's own and the starter pack's follow from the rest. The grounds are the
    /// Daily Lot's, and the prize the one the player has not been shown yet; each is left out while there is none. Reading is
    /// strict: a text that holds anything else is no book.
    /// </summary>
    public static class ShopBookJson
    {
        public const string Format = "covered-lot-shop";
        public const int FormatVersion = 1;

        private const string SkinsMember = "skins";
        private const string SkinInUseMember = "skinInUse";
        private const string StarterPackMember = "starterPack";
        private const string AdsRemovedMember = "adsRemoved";
        private const string GroundsMember = "grounds";
        private const string PrizeMember = "prize";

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
            members.Add(new JsonMember(AdsRemovedMember, book.AdsRemoved ? JsonBoolean.True : JsonBoolean.False));
            if (book.Earned.Count > 0)
            {
                members.Add(new JsonMember(GroundsMember, NamesOf(book.Earned)));
            }

            if (book.Prize.TryGet(out LotSkin prize))
            {
                members.Add(new JsonMember(PrizeMember, new JsonString(NameOf(prize))));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<ShopBook> Read(string text) => BookJson.Read<ShopBook>(text, Format, FormatVersion, BookOf);

        private static JsonArray NamesOf(ReadOnlyArray<LotSkin> skins) => BookJson.ArrayOf(skins, skin => new JsonString(NameOf(skin)));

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
            bool? adsRemoved = AnswerFields.BooleanIn(root, AdsRemovedMember);
            if (!bought.TryGet(out ReadOnlyArray<LotSkin> skins) || !earned.TryGet(out ReadOnlyArray<LotSkin> grounds) || !prizeRead
                || !inUse.TryGet(out LotSkin skin) || !starterPack.TryGet(out StarterPackMark mark) || !(adsRemoved is bool removed))
            {
                return null;
            }

            if (prize.TryGet(out LotSkin given) && !grounds.Contains(given))
            {
                root.Report(PrizeMember, "is no ground of the player's");
                return null;
            }

            ShopBook book = new(skins, grounds, prize, LotSkin.Concrete, mark, removed);
            if (!book.Has(skin))
            {
                root.Report(SkinInUseMember, "is no skin of the player's");
                return null;
            }

            return book.WithInUse(skin);
        }

        private static Option<LotSkin> SkinNamed(string name) => WireNames.Named(Skins, NameOf, name);

        private static Option<StarterPackMark> MarkNamed(string name) => WireNames.Named(Marks, NameOf, name);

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
