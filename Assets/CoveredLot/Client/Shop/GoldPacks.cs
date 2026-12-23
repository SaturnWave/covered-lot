using System;
using System.Collections.Generic;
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
    /// The packs of gold (docs/design-q198/pick/shop.html, "packs" and "owned"): each as the coins it buys, all coins of one
    /// size, so that a pile shows how much it is, with the amount and the price on a tag. A press on a pack buys it.
    /// </summary>
    internal static class GoldPacks
    {
        /// <summary>All of them in one row, small, where the starter pack stands over or beside them.</summary>
        public static VisualElement InARow(Ink ink, ReadOnlyArray<GoldPackPicture> packs, Action<StoreProduct> buy) =>
            InRows(ink, packs, new[] { packs.Count }, buy);

        /// <summary>In the starter pack's place, large: the largest in a row of its own on a narrow window, and each of them on an inner screen held upright.</summary>
        public static VisualElement InThePacksPlace(Ink ink, ReadOnlyArray<GoldPackPicture> packs, WindowShape window, Action<StoreProduct> buy) =>
            InRows(ink, packs, RowsIn(window), buy);

        /// <summary>How many packs stand in each row, from the top.</summary>
        private static int[] RowsIn(WindowShape window) => window.Ticket switch
        {
            TicketForm.Wide => new[] { 2, 2 },
            TicketForm.Square => window.FoldsAcrossTheMiddle ? new[] { 2, 2 } : new[] { 1, 1, 1, 1 },
            _ => new[] { 3, 1 },
        };

        private static VisualElement InRows(Ink ink, ReadOnlyArray<GoldPackPicture> packs, IEnumerable<int> rows, Action<StoreProduct> buy)
        {
            VisualElement all = Classed.Element(StyleNames.GoldPacks, PickingMode.Ignore);
            int next = 0;
            foreach (int count in rows)
            {
                VisualElement row = Classed.Element(StyleNames.GoldPackRow, PickingMode.Ignore);
                for (int place = 0; place < count; place++)
                {
                    VisualElement pack = PackOf(ink, packs[next++], buy);
                    pack.EnableInClassList(StyleNames.GoldPackLone, count == 1);
                    pack.EnableInClassList(StyleNames.GoldPackFirstOfTwo, count == 2 && place == 0);
                    row.Add(pack);
                }

                all.Add(row);
            }

            return all;
        }

        /// <summary>A pack: its coins, and under them its amount and its price, or beside them where it has a row to itself.</summary>
        private static VisualElement PackOf(Ink ink, GoldPackPicture pack, Action<StoreProduct> buy)
        {
            VisualElement made = Classed.Box(
                StyleNames.GoldPack,
                new CoinsFigure(ink, pack.Stacks),
                Classed.Box(
                    StyleNames.GoldPackPrint,
                    PaperText.Print(StyleNames.GoldPackAmount, pack.Amount),
                    new CreamTag(ink, StyleNames.PriceTag, pack.Price)));
            Classed.OpenByAPress(made, () => buy(pack.Product));
            return made;
        }
    }
}
