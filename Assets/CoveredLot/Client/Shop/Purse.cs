using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>The player's gold at the end of the shop's bar: a stack of coins, and how much it is.</summary>
    internal sealed class Purse : VisualElement
    {
        private readonly Label _gold = Classed.Label(StyleNames.PurseGold, PickingMode.Ignore);

        public Purse(Ink ink)
        {
            AddToClassList(StyleNames.Purse);
            pickingMode = PickingMode.Ignore;
            Add(CoinsFigure.OfAnAmount(ink));
            Add(_gold);
        }

        public string Gold
        {
            get => _gold.text;
            set => _gold.text = value;
        }
    }
}
