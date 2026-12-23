using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// An index tab that stands up from a sheet's head (docs/design-q198/pick/league.css, ".tab"): the sheet's own paper with
    /// its upper corners cut, or, while the page is another tab's, a darker one that stands lower behind it.
    /// </summary>
    public sealed class PaperTab : VisualElement
    {
        private const float Cut = 8f;

        private readonly Ink _ink;
        private readonly Action _pressed;
        private readonly Label _word = Classed.Label(StyleNames.PaperTabWord, PickingMode.Ignore);
        private readonly Vector2[] _corners = new Vector2[6];
        private bool _isOn;

        public PaperTab(Ink ink, Action pressed)
        {
            _ink = ink;
            _pressed = pressed;
            AddToClassList(StyleNames.PaperTab);
            AddToClassList(StyleNames.Pressable);
            Add(_word);
            this.AddManipulator(new Clickable(pressed));
            generateVisualContent += Draw;
        }

        public string Word
        {
            get => _word.text;
            set => _word.text = value;
        }

        /// <summary>Whether the page is this tab's.</summary>
        public bool IsOn
        {
            get => _isOn;
            set
            {
                _isOn = value;
                EnableInClassList(StyleNames.PaperTabOn, value);
                MarkDirtyRepaint();
            }
        }

        /// <summary>Does what a press does, as the development builds' captures run presses the tab.</summary>
        internal void ScriptPress() => _pressed();

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            if (!_ink.IsResolved || !(width > 0f) || !(height > 0f))
            {
                return;
            }

            _corners[0] = new Vector2(Cut, 0f);
            _corners[1] = new Vector2(width - Cut, 0f);
            _corners[2] = new Vector2(width, Cut);
            _corners[3] = new Vector2(width, height);
            _corners[4] = new Vector2(0f, height);
            _corners[5] = new Vector2(0f, Cut);
            Shapes.FillPolygon(context, _corners, _corners.Length, Vector2.zero, _isOn ? _ink.Cream : _ink.PaperSide);
        }
    }
}
