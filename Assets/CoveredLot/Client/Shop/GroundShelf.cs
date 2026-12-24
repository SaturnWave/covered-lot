using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Shop;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// The shelf of the Daily Lot's grounds under the shop's wares (docs/design-q198/pick/shop.css, "grounds"): each a
    /// <see cref="SkinTile"/> whose lot is half emptied, so that the ground's pattern is seen. A press on one looks at it,
    /// whether it is the player's or not.
    /// </summary>
    internal static class GroundShelf
    {
        /// <param name="look">Looks at a ground.</param>
        /// <param name="use">Puts one of the player's in use.</param>
        public static VisualElement Of(Ink ink, ReadOnlyArray<ShopSkinPicture> grounds, WindowShape window, Action<LotSkin> look, Action<LotSkin> use)
        {
            // On an inner screen held upright the fold stands between two and two. A square window leaves the lots less height.
            int inARow = window.FoldsDownTheMiddle ? grounds.Count / 2 : grounds.Count;
            PicturedLot lot = PicturedLot.HalfEmptied(new LotCells(across: 5, down: window.Ticket == TicketForm.Square ? 3 : 4));
            VisualElement shelf = Classed.Element(StyleNames.Grounds, PickingMode.Ignore);
            VisualElement row = shelf;
            for (int index = 0; index < grounds.Count; index++)
            {
                if (index % inARow == 0)
                {
                    row = Classed.Element(StyleNames.GroundsRow, PickingMode.Ignore);
                    shelf.Add(row);
                }

                ShopSkinPicture ground = grounds[index];
                Action looked = () => look(ground.Skin);
                row.Add(SkinTile.Of(ink, ground, lot, Option.Some(looked), () => use(ground.Skin)));
            }

            return shelf;
        }
    }
}
