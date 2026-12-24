using System;
using CoveredLot.Core;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// INSIGHT (Q28, Q105, Q229): the booster whose badge counts the charges the player holds. While they pick the cover it lifts
    /// it reads CANCEL, and while it can lift none it is faded, by the veil the play screen gives it.
    /// </summary>
    internal sealed class InsightColumn : BoosterColumn
    {
        private readonly Label _count = Classed.Label(StyleNames.BoosterCount, PickingMode.Ignore);

        public InsightColumn(Action pressed)
            : base(Icon.Eye, 24f, Copy.InsightCaption, pressed) => Plate.Add(_count);

        public void Paint(InsightPlatePicture picture, bool isPicking)
        {
            _count.text = picture.Count;
            ShowAtWork(isPicking);
            SetCaption(isPicking ? Copy.CancelCaption : Copy.InsightCaption);
            EnableInClassList(StyleNames.Faded, picture.IsDull && !isPicking);
        }
    }
}
