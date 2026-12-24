using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Shop
{
    /// <summary>
    /// A line of words painted with a stencil on a tarp or on the ground (docs/design-q198/pick/b.js, "stencil"): the widest and
    /// heaviest letters, each crossed by the bridges that hold a stencil together, through which what lies behind them shows.
    /// </summary>
    internal sealed class PaintedWord : VisualElement
    {
        // Every measure below is a share of the letters' size.

        /// <summary>The line's height, which is that of its capitals.</summary>
        private const float LineHeight = 0.7f;

        /// <summary>Where the highest bridge begins from the line's top, and the height of a letter they are shares of.</summary>
        private const float BridgesFrom = -0.014f;
        private const float LetterHeight = 0.71f;
        private const float BridgeWidth = 0.042f;

        /// <summary>The space the sheet puts between two letters, which draws them together. The design counts half of one as a part of a line's width.</summary>
        private const float LetterSpace = -0.03f;

        /// <summary>What the letters' own box has past their width, in units: Unity's text asks for a little more than its letters take.</summary>
        private const float PastTheLetters = 4f;

        private readonly Label _letters = Classed.Label(StyleNames.PaintedLetters, PickingMode.Ignore);
        private readonly VisualElement _overLetters = Classed.Element(StyleNames.PaintedBridges, PickingMode.Ignore);
        private readonly Func<Color> _behind;

        /// <summary>The bridges at a size of one, and the line's width; none until the letters are measured, in the size the sheet gives them.</summary>
        private readonly List<Rect> _bridges = new();
        private float _width;
        private float _size;

        /// <param name="words">The line, in capitals.</param>
        /// <param name="behind">The colour of what it is painted on.</param>
        public PaintedWord(string words, Func<Color> behind)
        {
            _behind = behind;
            _letters.text = words;
            AddToClassList(StyleNames.PaintedWord);
            pickingMode = PickingMode.Ignore;
            Add(_letters);
            Add(_overLetters);
            _overLetters.generateVisualContent += DrawBridges;
        }

        /// <summary>The size of the letters at which the line is this wide. It can be asked once the line has been laid out.</summary>
        public float SizeFor(float width)
        {
            Measure();
            return width / (_width + (LetterSpace / 2f));
        }

        /// <summary>Paints the letters in this size.</summary>
        public void SetSize(float size)
        {
            Measure();
            _size = size;
            _letters.style.fontSize = size;
            _letters.style.width = (_width * size) + PastTheLetters;
            style.height = LineHeight * size;
            _overLetters.MarkDirtyRepaint();
        }

        /// <summary>The bridges of each letter: how far across it one stands, and from where to where it runs down it. A letter without any stands by itself.</summary>
        private static Bridge[] BridgesOf(char letter) => letter switch
        {
            'S' => new Bridge[] { new(across: 0.62f, from: 0f, to: 0.3f), new(across: 0.38f, from: 0.7f, to: 1f) },
            'O' => new Bridge[] { new(across: 0.5f, from: 0f, to: 1f) },
            'B' or 'D' or 'E' or 'P' => new Bridge[] { new(across: 0.43f, from: 0f, to: 1f) },
            'L' => new Bridge[] { new(across: 0.47f, from: 0.6f, to: 1f) },
            'U' => new Bridge[] { new(across: 0.5f, from: 0.6f, to: 1f) },
            'R' => new Bridge[] { new(across: 0.385f, from: 0f, to: 0.7f) },
            'A' => new Bridge[] { new(across: 0.5f, from: 0.5f, to: 1f) },
            _ => Array.Empty<Bridge>(),
        };

        /// <summary>
        /// Measures the line, once, and finds where each letter's bridges lie. A letter ends where the line up to it does, so it
        /// is measured with that line, and the font's kerning counts.
        /// </summary>
        private void Measure()
        {
            if (_width > 0f)
            {
                return;
            }

            string words = _letters.text;
            _width = WidthOf(words);
            for (int index = 0; index < words.Length; index++)
            {
                Bridge[] bridges = BridgesOf(words[index]);
                if (bridges.Length == 0)
                {
                    continue;
                }

                float width = WidthOf(words.Substring(index, 1));
                float begin = WidthOf(words.Substring(0, index + 1)) - width;
                foreach (Bridge bridge in bridges)
                {
                    float middle = begin + (bridge.Across * (width + LetterSpace));
                    _bridges.Add(new Rect(
                        middle - (BridgeWidth / 2f),
                        BridgesFrom + (LetterHeight * bridge.From),
                        BridgeWidth,
                        LetterHeight * (bridge.To - bridge.From)));
                }
            }
        }

        private float WidthOf(string letters) =>
            _letters.MeasureTextSize(letters, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).x / _letters.resolvedStyle.fontSize;

        private void DrawBridges(MeshGenerationContext context)
        {
            foreach (Rect bridge in _bridges)
            {
                Shapes.FillRect(context.painter2D, bridge.x * _size, bridge.y * _size, bridge.width * _size, bridge.height * _size, _behind());
            }
        }

        private readonly struct Bridge
        {
            /// <remarks>Every call names all three, as shares side by side would swap unseen.</remarks>
            public Bridge(float across, float from, float to)
            {
                Across = across;
                From = from;
                To = to;
            }

            public float Across { get; }

            public float From { get; }

            public float To { get; }
        }
    }

    /// <summary>
    /// Painted lines, one under the other and all in one size: the one at which the widest of them fills the width of its place
    /// (docs/design-q198/pick/b.js, "fit"). Their own class gives that width.
    /// </summary>
    internal sealed class PaintedLines : VisualElement
    {
        private readonly List<PaintedWord> _lines = new();
        private float _fittedTo;

        /// <param name="behind">The colour of what they are painted on.</param>
        public PaintedLines(string className, IEnumerable<string> lines, Func<Color> behind)
        {
            AddToClassList(className);
            pickingMode = PickingMode.Ignore;
            foreach (string words in lines)
            {
                var line = new PaintedWord(words, behind);
                line.EnableInClassList(StyleNames.PaintedNext, _lines.Count > 0);
                _lines.Add(line);
                Add(line);
            }

            RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        private void Fit()
        {
            float width = contentRect.width;
            if (!(width > 0f) || Mathf.Approximately(width, _fittedTo))
            {
                return;
            }

            _fittedTo = width;
            float size = float.PositiveInfinity;
            foreach (PaintedWord line in _lines)
            {
                size = Mathf.Min(size, line.SizeFor(width));
            }

            foreach (PaintedWord line in _lines)
            {
                line.SetSize(size);
            }
        }
    }
}
