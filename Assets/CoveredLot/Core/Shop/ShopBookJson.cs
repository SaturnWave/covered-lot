using System;
using System.Collections.Generic;
using System.Linq;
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
    ///   "skins": ["brick", "asphalt"], "skinInUse": "brick", "starterPack": "seen", "adsRemoved": false
    /// }
    /// </code>
    /// The skins are those got for gold; every player's own and the starter pack's follow from the rest. Reading is strict: a
    /// text that holds anything else is no book.
    /// </summary>
    public static class ShopBookJson
    {
        public const string Format = "covered-lot-shop";
        public const int FormatVersion = 1;

        private const string SkinsMember = "skins";
        private const string SkinInUseMember = "skinInUse";
        private const string StarterPackMember = "starterPack";
        private const string AdsRemovedMember = "adsRemoved";

        private static readonly ReadOnlyArray<LotSkin> Skins = ReadOnlyArray.Of(
            LotSkin.Concrete, LotSkin.Slate, LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick);

        private static readonly ReadOnlyArray<StarterPackMark> Marks = ReadOnlyArray.Of(StarterPackMark.NotSeen, StarterPackMark.Seen, StarterPackMark.Bought);

        public static string Write(ShopBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(SkinsMember, BookJson.ArrayOf(book.Bought, skin => new JsonString(NameOf(skin)))));
            members.Add(new JsonMember(SkinInUseMember, new JsonString(NameOf(book.InUse))));
            members.Add(new JsonMember(StarterPackMember, new JsonString(NameOf(book.StarterPack))));
            members.Add(new JsonMember(AdsRemovedMember, book.AdsRemoved ? JsonBoolean.True : JsonBoolean.False));
            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<ShopBook> Read(string text) => BookJson.Read<ShopBook>(text, Format, FormatVersion, BookOf);

        private static string NameOf(LotSkin skin) => skin switch
        {
            LotSkin.Concrete => "concrete",
            LotSkin.Slate => "slate",
            LotSkin.Asphalt => "asphalt",
            LotSkin.Sandstone => "sandstone",
            LotSkin.Brick => "brick",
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
            Option<ReadOnlyArray<LotSkin>> bought = BoughtIn(root);
            Option<LotSkin> inUse = AnswerFields.NamedIn(root, SkinInUseMember, SkinNamed, "is no skin");
            Option<StarterPackMark> starterPack = AnswerFields.NamedIn(root, StarterPackMember, MarkNamed, "is no mark of the starter pack");
            bool? adsRemoved = AnswerFields.BooleanIn(root, AdsRemovedMember);
            if (!bought.TryGet(out ReadOnlyArray<LotSkin> skins) || !inUse.TryGet(out LotSkin skin) || !starterPack.TryGet(out StarterPackMark mark) || !(adsRemoved is bool removed))
            {
                return null;
            }

            ShopBook book = new(skins, LotSkin.Concrete, mark, removed);
            if (!book.Has(skin))
            {
                root.Report(SkinInUseMember, "is no skin of the player's");
                return null;
            }

            return book.WithInUse(skin);
        }

        private static Option<LotSkin> SkinNamed(string name) => WireNames.Named(Skins, NameOf, name);

        private static Option<StarterPackMark> MarkNamed(string name) => WireNames.Named(Marks, NameOf, name);

        /// <summary>The skins got for gold; None after reporting why they do not read.</summary>
        private static Option<ReadOnlyArray<LotSkin>> BoughtIn(JsonFields root)
        {
            JsonArray? names = root.RequiredArray(SkinsMember);
            if (names == null)
            {
                return Option.None<ReadOnlyArray<LotSkin>>();
            }

            var skins = new List<LotSkin>(names.Items.Count);
            foreach (JsonValue item in names.Items)
            {
                if (!(item is JsonString name) || !SkinNamed(name.Value).TryGet(out LotSkin skin) || !ShopGold.IsForGold(skin) || skins.Contains(skin))
                {
                    root.Report(SkinsMember, "are not skins that gold buys, each once");
                    return Option.None<ReadOnlyArray<LotSkin>>();
                }

                skins.Add(skin);
            }

            return Option.Some(ReadOnlyArray.CopyOf(skins));
        }
    }
}
