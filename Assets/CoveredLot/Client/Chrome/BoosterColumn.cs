using System;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>A booster of the play screen (Covered Lot v2: the prototype's booster): its plate with its icon, and its caption under it.</summary>
    internal class BoosterColumn : VisualElement
    {
        private readonly Label _caption = Classed.Label(StyleNames.BoosterCaption, PickingMode.Ignore);

        /// <param name="size">How large the design has this icon: the eye 24 units, the pencil 23.</param>
        public BoosterColumn(Icon icon, float size, string caption, Action pressed)
        {
            AddToClassList(StyleNames.Booster);
            pickingMode = PickingMode.Ignore;
            Plate = new PlateButton(chamfer: 7, depth: 5, pressed);
            Plate.AddToClassList(StyleNames.Press4);
            Plate.AddToClassList(StyleNames.Booster);
            Plate.Face.Add(new IconFigure(icon, size, 2.2f, IconStroke.Round));
            ShowAtWork(false);
            SetCaption(caption);
            Add(Plate);
            Add(_caption);
        }

        public PlateButton Plate { get; }

        /// <summary>Shows the booster at work, its plate cream, or at rest, its plate dark.</summary>
        public void ShowAtWork(bool isAtWork) => Plate.SetTone(isAtWork ? PlateTone.On : PlateTone.Dark);

        protected void SetCaption(string caption) => _caption.text = caption;
    }
}
