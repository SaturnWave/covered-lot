using System;
using CoveredLot.Core;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>
    /// PLAY as design A's home has it (Q174, Q180): the triangle and the word over the level's line, on a red face of 66 units
    /// with corners cut 10, on a base of 7.
    /// </summary>
    internal sealed class PlayPlate : PlateButton
    {
        private readonly Label _line = Classed.Label(StyleNames.PlayLine, PickingMode.Ignore);

        public PlayPlate(Action pressed)
            : base(chamfer: 10, depth: 7, pressed)
        {
            SetTone(PlateTone.Accent);
            AddToClassList(StyleNames.PlayButton);
            AddToClassList(StyleNames.Press6);
            VisualElement words = Classed.Element(StyleNames.PlayWords, PickingMode.Ignore);
            AddWords(words, triangle: 22f);
            Face.Add(Classed.Box(StyleNames.PlayStack, words, _line));
        }

        /// <summary>The line under the word: "LEVEL 34".</summary>
        public string Line
        {
            get => _line.text;
            set => _line.text = value;
        }

        /// <summary>PLAY's words: the triangle at this size, then PLAY.</summary>
        internal static void AddWords(VisualElement parent, float triangle)
        {
            parent.Add(new IconFigure(Icon.Play, triangle, 0f, IconStroke.Filled));
            Label word = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            word.text = Copy.Caps(Copy.Play);
            parent.Add(word);
        }
    }
}
