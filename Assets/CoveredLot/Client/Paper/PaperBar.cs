using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>The bar over a page of paper: the plate that leads back, and the page's name.</summary>
    public sealed class PaperBar : VisualElement
    {
        private readonly PlateButton _back;
        private readonly Label _title = Classed.Label(StyleNames.RulesTitle, PickingMode.Ignore);

        /// <param name="leave">What the way back does.</param>
        public PaperBar(Action leave)
        {
            AddToClassList(StyleNames.PaperBar);
            pickingMode = PickingMode.Ignore;
            _back = new PlateButton(chamfer: 6, depth: 5, leave);
            _back.SetTone(PlateTone.Dark);
            _back.AddToClassList(StyleNames.Press4);
            _back.Face.Add(new IconFigure(Icon.Back, 21f, 2.4f, IconStroke.Round));
            Add(_back);
            Add(_title);
        }

        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Does what a press on the way back does, as the development builds' captures run presses it.</summary>
        internal void ScriptPress() => _back.ScriptPress();
    }
}
