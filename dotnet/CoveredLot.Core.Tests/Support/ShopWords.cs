using System.Linq;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>What the shop's pictures say, each part in one line, as the tests compare them with the design's.</summary>
    internal static class ShopWords
    {
        /// <summary>The goods for money: "STARTER PACK ... NEW $1.99 | 600 $1.99 (3) | ... | REMOVE ADS ... $4.99 | RESTORE PURCHASES", or what stands in their place.</summary>
        public static string Of(ShopGoodsPicture goods) => goods switch
        {
            ShopGoodsPicture.OnSale sale => string.Join(" | ", sale.Packs.Select(Of)
                .Prepend(sale.StarterPack.TryGet(out StarterPackPicture? pack) ? Of(pack) : "no starter pack")
                .Append(Of(sale.RemoveAds))
                .Append(sale.Restore)),
            ShopGoodsPicture.Covered covered => "covered: " + covered.Why,
            ShopGoodsPicture.Awaited awaited => "awaited: " + awaited.Words,
            ShopGoodsPicture.Missing missing => "missing: " + missing.TryAgain,
            _ => throw new XunitException("Not the goods of the shop."),
        };

        /// <summary>"STARTER PACK, 1,200 GOLD AND THE SLATE SKIN, ONCE PER PLAYER, NEW, $1.99 (9 7 4)"</summary>
        public static string Of(StarterPackPicture pack) =>
            string.Join(", ", new[] { pack.Top + " " + pack.Bottom, pack.Holds, pack.Once, pack.Badge.Or("seen"), pack.Price }) + " " + StacksOf(pack.Stacks);

        /// <summary>"1,700 $4.99 (5 3)"</summary>
        public static string Of(GoldPackPicture pack) => pack.Amount + " " + pack.Price + " " + StacksOf(pack.Stacks);

        public static string Of(RemoveAdsPicture ads) => ads switch
        {
            RemoveAdsPicture.Plate plate => plate.Name + ", " + plate.Brings + " " + plate.Price,
            RemoveAdsPicture.Tile tile => tile.Words,
            _ => throw new XunitException("Not what stands for Remove Ads."),
        };

        /// <summary>"SANDSTONE 2,100 GOLD WORTH $6.97", "CONCRETE IN USE", "SLATE [USE]", "TIMBER AT 30 DAYS".</summary>
        public static string Of(ShopSkinPicture skin) => skin.Name + " " + Of(skin.Terms);

        public static string Of(SkinTermsPicture terms) => terms switch
        {
            SkinTermsPicture.ForGold gold => gold.Price + (gold.Worth.TryGet(out string? worth) ? " " + worth : string.Empty),
            SkinTermsPicture.Theirs theirs => "[" + theirs.Use + "]",
            SkinTermsPicture.InUse inUse => inUse.Words,
            SkinTermsPicture.ForDays days => days.Words,
            _ => throw new XunitException("Not a skin's terms."),
        };

        private static string StacksOf(ReadOnlyArray<int> stacks) => "(" + string.Join(" ", stacks.Select(DuelWords.Number)) + ")";
    }
}
