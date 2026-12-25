using System;
using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Shop
{
    /// <summary>The skins' names in what the game keeps: the phone's book of the shop, and the copy of a player's progress online.</summary>
    internal static class SkinNames
    {
        private static readonly ReadOnlyArray<LotSkin> Skins = ReadOnlyArray.Of(
            LotSkin.Concrete, LotSkin.Slate, LotSkin.Asphalt, LotSkin.Sandstone, LotSkin.Brick,
            LotSkin.Cobble, LotSkin.Timber, LotSkin.Marble, LotSkin.Brass);

        internal static string Of(LotSkin skin) => skin switch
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
            _ => throw new ArgumentOutOfRangeException(nameof(skin), skin, "This skin has no name to be kept by."),
        };

        internal static Option<LotSkin> Named(string name) => WireNames.Named(Skins, Of, name);

        internal static JsonArray JsonOf(ReadOnlyArray<LotSkin> skins) => BookJson.ArrayOf(skins, skin => new JsonString(Of(skin)));

        /// <summary>The member's skins, each one of a kind and there once; None after reporting why they do not read.</summary>
        internal static Option<ReadOnlyArray<LotSkin>> In(JsonFields root, string member, Func<LotSkin, bool> isOfTheKind, string problem)
        {
            JsonArray? names = root.RequiredArray(member);
            if (names == null)
            {
                return Option.None<ReadOnlyArray<LotSkin>>();
            }

            var skins = new List<LotSkin>(names.Items.Count);
            foreach (JsonValue item in names.Items)
            {
                if (!(item is JsonString name) || !Named(name.Value).TryGet(out LotSkin skin) || !isOfTheKind(skin) || skins.Contains(skin))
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
