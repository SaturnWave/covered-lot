using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A line of capitals whose letters are as large as makes it as wide as its place (docs/design-q198/pick/shop.html,
    /// "asWide"). They are measured once, in the size the sheet gives them.
    /// </summary>
    internal sealed class WideLine : VisualElement
    {
        /// <summary>The line's height, as a share of its letters' size: that of its capitals.</summary>
        private const float LineHeight = 0.73f;

        /// <summary>What the letters' own box has past their width, in units: Unity's text asks for a little more than its letters take.</summary>
        private const float PastTheLetters = 4f;

        private readonly Label _letters = Classed.Label(StyleNames.WideLineLetters, PickingMode.Ignore);

        /// <summary>The line's width in letters of the size 1; zero until they are measured.</summary>
        private float _widthOfOne;
        private float _fittedTo;

        /// <param name="className">The class of the line's place.</param>
        public WideLine(string className, string words)
        {
            _letters.text = words;
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            Add(_letters);
            RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        private void Fit()
        {
            float width = layout.width;
            if (!(width > 0f) || Mathf.Approximately(width, _fittedTo))
            {
                return;
            }

            _fittedTo = width;
            if (!(_widthOfOne > 0f))
            {
                _widthOfOne = _letters.MeasureTextSize(_letters.text, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).x / _letters.resolvedStyle.fontSize;
            }

            float size = width / _widthOfOne;
            _letters.style.fontSize = size;
            _letters.style.width = width + PastTheLetters;
            style.height = LineHeight * size;
        }
    }
}
