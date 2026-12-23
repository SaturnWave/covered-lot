using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// What stands under the shop's ground while the store sells (docs/design-q198/pick/shop.html, "under"): the plate that sells
    /// Remove Ads, or the tile that says they are gone, and the words that bring back what the player has bought before.
    /// </summary>
    internal static class ShopFoot
    {
        public static VisualElement Of(Ink ink, ShopGoodsPicture.OnSale goods, Action<StoreProduct> buy, Action restore)
        {
            Label words = PaperText.Print(StyleNames.Restore, goods.Restore);
            Classed.OpenByAPress(words, restore);
            return Classed.Box(StyleNames.ShopFoot, RemoveAdsOf(ink, goods.RemoveAds, () => buy(StoreProduct.RemoveAds)), words);
        }

        private static VisualElement RemoveAdsOf(Ink ink, RemoveAdsPicture ads, Action buy) => ads switch
        {
            RemoveAdsPicture.Plate plate => PlateOf(ink, plate, buy),
            RemoveAdsPicture.Tile tile => FlatTile.With(Icon.NoAds, tile.Words),
            _ => throw new ArgumentOutOfRangeException(nameof(ads), "The shop has no plate for these ads."),
        };

        private static VisualElement PlateOf(Ink ink, RemoveAdsPicture.Plate ads, Action buy)
        {
            var plate = new PlateButton(chamfer: 8, depth: 5, buy);
            plate.SetTone(PlateTone.Dark);
            plate.AddToClassList(StyleNames.AdsPlate);
            plate.AddToClassList(StyleNames.Press4);
            plate.Face.Add(new IconFigure(Icon.NoAds, 26f, 2.3f, IconStroke.Round));
            plate.Face.Add(Classed.Box(
                StyleNames.AdsWords,
                PaperText.Print(StyleNames.AdsName, ads.Name),
                PaperText.Fitted(StyleNames.AdsBrings, ads.Brings)));
            plate.Face.Add(new CreamTag(ink, StyleNames.PriceTag, ads.Price));
            return plate;
        }
    }
}
