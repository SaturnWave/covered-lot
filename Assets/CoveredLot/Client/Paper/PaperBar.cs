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
        private readonly Action _leave;
        private readonly Label _title = Classed.Label(StyleNames.RulesTitle, PickingMode.Ignore);

        /// <param name="leave">What the way back does.</param>
        public PaperBar(Action leave)
        {
            _leave = leave;
            AddToClassList(StyleNames.PaperBar);
            pickingMode = PickingMode.Ignore;
            var back = new PlateButton(chamfer: 6, depth: 5, leave);
            back.SetTone(PlateTone.Dark);
            back.AddToClassList(StyleNames.Press4);
            back.Face.Add(new IconFigure(Icon.Back, 21f, 2.4f, IconStroke.Round));
            Add(back);
            Add(_title);
        }

        public string Title
        {
            get => _title.text;
            set => _title.text = value;
        }

        /// <summary>Android's Back on the page: does what a press on the way back does.</summary>
        internal void Back() => _leave();
    }
}
