using CoveredLot.Client.Chrome;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The caption over a rewind's lengths on the fail card: its words, its line and its price, with the HUD's dots between
    /// them ("REWIND", a dot, "UP TO 2 MOVES", a dot, "50 GOLD"). Where the card has no room for the next words, they go on
    /// to a new line: at 360 units "NOT ENOUGH GOLD" did not fit beside the rest, and the card cut it at its edge (Q156's
    /// phone check). Each dot belongs to the words after it, and a dot that the wrap puts at the start of a line is hidden,
    /// its words drawn back over it. Neither moves anything in the layout, so the caption wraps at the same place before and
    /// after.
    /// </summary>
    public sealed class OfferCaption : VisualElement
    {
        /// <summary>A dot's advance, in units: the HUD's middle dot at the caption's size.</summary>
        private const float DotWidth = 12f;

        /// <summary>The height of a dot's line, in units.</summary>
        private const float DotHeight = 10f;

        public OfferCaption()
        {
            AddToClassList(StyleNames.OfferCaption);
            pickingMode = PickingMode.Ignore;
        }

        /// <summary>Adds the words at the caption's end, after a dot unless they are its first.</summary>
        public void AddWords(string words)
        {
            Label label = Classed.Label(StyleNames.OfferPrice, PickingMode.Ignore);
            label.text = words;
            if (childCount == 0)
            {
                Add(label);
                return;
            }

            VisualElement part = Classed.Element(StyleNames.OfferCaptionPart, PickingMode.Ignore);
            var dot = new SeparatorFigure(dash: false, DotWidth, DotHeight);
            part.Add(dot);
            part.Add(label);
            part.RegisterCallback<GeometryChangedEvent>(_ => HideTheDotAtALineStart(part, dot));
            Add(part);
        }

        /// <summary>
        /// Hides the part's dot and draws its words back over it when the part starts a line, as far to the left as the
        /// caption's first words; shows the dot where the part follows other words.
        /// </summary>
        private void HideTheDotAtALineStart(VisualElement part, SeparatorFigure dot)
        {
            bool startsALine = part.layout.x <= this[0].layout.x + 0.5f;
            dot.style.visibility = startsALine ? Visibility.Hidden : Visibility.Visible;
            part.style.translate = new Translate(startsALine ? -DotWidth : 0f, 0f);
        }
    }
}
