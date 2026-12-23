using CoveredLot.Core.Shop;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>The plate on home's bar that leads to the shop (docs/design-q198/pick/home.html, "gold"): the player's gold, and a badge while the starter pack waits there unseen.</summary>
    public sealed class ShopPlatePicture
    {
        private ShopPlatePicture(ShopInShort shop)
        {
            Gold = Copy.GoldFigure(shop.Gold);
            Badge = shop.IsNew ? Option.Some(Copy.NewBadge) : Option.None<string>();
        }

        public string Gold { get; }

        public Option<string> Badge { get; }

        public static ShopPlatePicture Of(ShopInShort shop) => new(shop);
    }
}
