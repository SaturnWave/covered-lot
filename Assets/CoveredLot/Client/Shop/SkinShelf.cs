using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>How large the shop shows its skins, which follows from what stands over or beside them. Closed set.</summary>
    internal enum SkinSize
    {
        /// <summary>With the starter pack: on a narrow window all in one row.</summary>
        BesideThePack,

        /// <summary>With the gold in the starter pack's place, and wherever there are five of them.</summary>
        BesideTheGold,

        /// <summary>Where nothing is sold for money: two and two, as large as that lets them be.</summary>
        Largest,
    }

    /// <summary>
    /// The skins in the shop (docs/design-q198/pick/shop.html, "skins"): each a small lot on its own ground, with its name and
    /// what it costs, or that the player's lots have it. The rule that a skin changes nothing but the look stands under them,
    /// or in the room their last row leaves. A press on a skin chooses it.
    /// </summary>
    internal static class SkinShelf
    {
        public static VisualElement Of(Ink ink, ShopPicture shop, SkinSize size, WindowShape window, Action<LotSkin> choose)
        {
            int inARow = Mathf.Min(ColumnsFor(size, window), shop.Skins.Count);
            VisualElement rows = Classed.Element(StyleNames.SkinRows, PickingMode.Ignore);
            VisualElement row = Classed.Element(StyleNames.SkinRow, PickingMode.Ignore);
            for (int index = 0; index < shop.Skins.Count; index++)
            {
                if (index % inARow == 0)
                {
                    row = Classed.Element(StyleNames.SkinRow, PickingMode.Ignore);
                    rows.Add(row);
                }

                row.Add(SkinOf(ink, shop.Skins[index], size, window, choose));
            }

            VisualElement shelf = Classed.Box(StyleNames.Skins, rows);
            shelf.AddToClassList(ClassOf(size));
            VisualElement rule = PaperText.Sentence(StyleNames.SkinsRule, shop.SkinsRule);
            int left = (inARow - (shop.Skins.Count % inARow)) % inARow;
            if (size == SkinSize.BesideTheGold && left > 0)
            {
                rule.AddToClassList(left == 1 ? StyleNames.SkinsRuleInAPlace : StyleNames.SkinsRuleInTheRest);
                row.Add(rule);
            }
            else
            {
                shelf.Add(rule);
            }

            return shelf;
        }

        private static string ClassOf(SkinSize size) => size switch
        {
            SkinSize.BesideThePack => StyleNames.SkinsBesideThePack,
            SkinSize.BesideTheGold => StyleNames.SkinsBesideTheGold,
            SkinSize.Largest => StyleNames.SkinsLargest,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, "The skins have no class for this size."),
        };

        private static int ColumnsFor(SkinSize size, WindowShape window) => size switch
        {
            SkinSize.BesideThePack => window.Ticket is TicketForm.Square or TicketForm.Wide ? 2 : 4,
            SkinSize.BesideTheGold => window.Ticket switch
            {
                TicketForm.Tall => 5,
                TicketForm.Square when !window.FoldsAcrossTheMiddle => 2,
                _ => 3,
            },
            SkinSize.Largest => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, "The skins stand in no rows of this size."),
        };

        /// <summary>The lot that pictures a skin: with more rows where its place is higher than wide.</summary>
        private static PicturedLot LotFor(SkinSize size, WindowShape window) => (size, window.Ticket) switch
        {
            (SkinSize.Largest, TicketForm.Square) => PicturedLot.Taller,
            (SkinSize.BesideTheGold, TicketForm.Wide) => PicturedLot.Taller,
            (SkinSize.BesideTheGold, TicketForm.Square) when window.FoldsAcrossTheMiddle => PicturedLot.ShowingItsGround(new LotCells(across: 5, down: 7)),
            _ => PicturedLot.Small,
        };

        private static VisualElement SkinOf(Ink ink, ShopSkinPicture skin, SkinSize size, WindowShape window, Action<LotSkin> choose)
        {
            VisualElement print = Classed.Box(StyleNames.SkinPrint, PaperText.Print(StyleNames.SkinName, skin.Name));
            AddTerms(print, skin, choose);
            VisualElement made = Classed.Box(StyleNames.ShopSkin, new SmallLotFigure(ink, LotFor(size, window), () => ink.GroundOf(skin.Skin)), print);
            if (skin.Terms is not SkinTermsPicture.InUse)
            {
                Classed.OpenByAPress(made, () => choose(skin.Skin));
            }

            return made;
        }

        private static void AddTerms(VisualElement print, ShopSkinPicture skin, Action<LotSkin> choose)
        {
            switch (skin.Terms)
            {
                case SkinTermsPicture.ForGold terms:
                    print.Add(PaperText.Print(StyleNames.SkinTerm, terms.Price));
                    if (terms.Worth.TryGet(out string? worth))
                    {
                        print.Add(PaperText.Print(StyleNames.SkinTerm, worth));
                    }

                    break;
                case SkinTermsPicture.Theirs terms:
                    print.Add(UsePlate(terms.Use, () => choose(skin.Skin)));
                    break;
                case SkinTermsPicture.InUse terms:
                    Label inUse = PaperText.Print(StyleNames.SkinTerm, terms.Words);
                    inUse.AddToClassList(StyleNames.SkinInUse);
                    print.Add(inUse);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(skin), "The shelf has no print for these terms.");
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
