using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// A skin in the shop (docs/design-q198/pick/shop.html, "skins"): a small lot on its own ground, and with it its name and
    /// what the player gives for it, the days that earn it, the plate that puts it in use, or that their lots have it.
    /// </summary>
    internal static class SkinTile
    {
        /// <param name="skin">The skin.</param>
        /// <param name="lot">The lot that stands on its ground.</param>
        /// <param name="pressed">What a press on the skin does; None where it does nothing.</param>
        /// <param name="use">What the plate does that puts it in use.</param>
        public static VisualElement Of(Ink ink, ShopSkinPicture skin, PicturedLot lot, Option<Action> pressed, Action use)
        {
            VisualElement print = Classed.Box(StyleNames.SkinPrint, PaperText.Print(StyleNames.SkinName, skin.Name));
            AddTerms(print, skin.Terms, use);
            VisualElement tile = Classed.Box(StyleNames.ShopSkin, new SmallLotFigure(ink, lot, () => ink.GroundOf(skin.Skin)), print);
            if (pressed.TryGet(out Action? open))
            {
                Classed.OpenByAPress(tile, open);
            }

            return tile;
        }

        private static void AddTerms(VisualElement print, SkinTermsPicture terms, Action use)
        {
            switch (terms)
            {
                case SkinTermsPicture.ForGold gold:
                    print.Add(PaperText.Print(StyleNames.SkinTerm, gold.Price));
                    if (gold.Worth.TryGet(out string? worth))
                    {
                        Label inMoney = PaperText.Money(StyleNames.SkinTerm, worth);
                        inMoney.AddToClassList(StyleNames.SkinInMoney);
                        print.Add(inMoney);
                    }

                    break;
                case SkinTermsPicture.ForDays days:
                    print.Add(PaperText.Print(StyleNames.SkinTerm, days.Words));
                    break;
                case SkinTermsPicture.Theirs theirs:
                    print.Add(UsePlate(theirs.Use, use));
                    break;
                case SkinTermsPicture.InUse inUse:
                    Label words = PaperText.Print(StyleNames.SkinTerm, inUse.Words);
                    words.AddToClassList(StyleNames.SkinInUse);
                    print.Add(words);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(terms), "The shop has no print for these terms.");
            }
        }

        private static PlateButton UsePlate(string word, Action pressed)
        {
            var plate = new PlateButton(chamfer: 4, depth: 4, pressed);
            plate.SetTone(PlateTone.On);
            plate.AddToClassList(StyleNames.SkinUse);
            plate.AddToClassList(StyleNames.Press4);
            plate.Face.Add(PaperText.Print(StyleNames.SkinUseWord, word));
            return plate;
        }
    }
}
