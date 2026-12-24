using System;
using System.Collections.Generic;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Chrome
{
    /// <summary>How the design breaks a paragraph's lines. Closed set.</summary>
    public enum TextWrap
    {
        /// <summary>Each line filled, but no lone word on the last (<c>text-wrap: pretty</c>).</summary>
        Pretty,

        /// <summary>No more lines than that, all about as long (<c>text-wrap: balance</c>).</summary>
        Balance,
    }

    /// <summary>
    /// A paragraph of the design's text, set as the design's browser sets it: its lines break where Core's
    /// <see cref="LineBreaks"/> puts them for its <see cref="TextWrap"/>, each run of words measured as one text
    /// in the paragraph's own font, and each line is a label of its own, as high as the design's line-height (the sheet
    /// gives each paragraph's lines their height), its text centred in it as the browser centres a line's glyphs in its line
    /// box. Unity's text has no line-height and fills each line as far as it goes, so the design's paragraphs are not set
    /// by it. The paragraph's width must come from its place (a fixed width, a stretch or a flex basis of none), never from
    /// its lines: it breaks its lines again, at the panel's next update, whenever its width or its text changes.
    /// </summary>
    public sealed class Paragraph : VisualElement
    {
        private readonly List<Label> _lines = new();
        private readonly TextWrap _wrap;
        private string _text;
        private float _brokenAt = float.NaN;
        private bool _breakQueued;

        public Paragraph(string text, TextWrap wrap = TextWrap.Pretty)
        {
            _text = text;
            _wrap = wrap;
            AddToClassList(StyleNames.Paragraph);
            pickingMode = PickingMode.Ignore;
            LineAt(0).text = text;
            RegisterCallback<GeometryChangedEvent>(_ => BreakSoon());
        }

        /// <summary>The width of the paragraph's widest line, in units, as its last break measured it; 0 before its first break.</summary>
        public float WidestLine { get; private set; }

        /// <summary>The paragraph's words, with a space between two, as its lines show them.</summary>
        public string Text
        {
            get => _text;
            set
            {
                if (value == _text)
                {
                    return;
                }

                _text = value;
                _brokenAt = float.NaN;
                BreakSoon();
            }
        }

        private void BreakSoon()
        {
            if (_breakQueued)
            {
                return;
            }

            _breakQueued = true;
            schedule.Execute(Break);
        }

        /// <summary>Breaks the words into lines at the paragraph's width, once it has one; a paragraph not laid out waits.</summary>
        private void Break()
        {
            _breakQueued = false;
            float width = contentRect.width;
            if (!(width > 0f) || width == _brokenAt)
            {
                // Not laid out yet (an element's size is NaN before its first layout), or already broken at this width.
                return;
            }

            _brokenAt = width;
            string[] words = _text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var runs = new MeasuredRuns(_lines[0], words);
            TextWidth room = MeasuredRuns.Sixtyfourths(width);
            ReadOnlyArray<int> breaks = _wrap switch
            {
                TextWrap.Pretty => LineBreaks.Pretty(runs, room),
                TextWrap.Balance => LineBreaks.Balanced(runs, room),
                _ => throw new InvalidOperationException("A paragraph's lines break in one of the ways TextWrap names."),
            };
            int line = 0;
            int start = 0;
            int widest = 0;
            foreach (int end in breaks)
            {
                LineAt(line++).text = string.Join(" ", words, start, end - start);
                widest = Math.Max(widest, runs.RunWidth(start, end - start).SixtyFourths);
                start = end;
            }

            LineAt(line++).text = string.Join(" ", words, start, words.Length - start);
            if (words.Length > start)
            {
                widest = Math.Max(widest, runs.RunWidth(start, words.Length - start).SixtyFourths);
            }

            WidestLine = widest / (float)TextWidth.PerUnit;
            while (_lines.Count > line)
            {
                _lines[_lines.Count - 1].RemoveFromHierarchy();
                _lines.RemoveAt(_lines.Count - 1);
            }

            TranslatedLabel.SetAlike(_lines);
        }

        private Label LineAt(int index)
        {
            while (_lines.Count <= index)
            {
                Label line = Classed.Label(StyleNames.Line, PickingMode.Ignore);
                _lines.Add(line);
                Add(line);
            }

            return _lines[index];
        }

        /// <summary>
        /// The paragraph's runs of words, each measured as one text by a line of the paragraph, which has its font: the
        /// generator's own width of the run, its letters' pairs and rounding included, as the run will stand on its line.
        /// Each run is measured once a break; the paragraph's words are few, so the runs asked for stay few.
        /// </summary>
        private sealed class MeasuredRuns : ILineWidths
        {
            private readonly Label _probe;
            private readonly string[] _words;
            private readonly Dictionary<(int First, int Length), TextWidth> _measured = new();

            public MeasuredRuns(Label probe, string[] words)
            {
                _probe = probe;
                _words = words;
            }

            public int WordCount => _words.Length;

            public TextWidth RunWidth(int first, int length)
            {
                if (_measured.TryGetValue((first, length), out TextWidth known))
                {
                    return known;
                }

                string run = string.Join(" ", _words, first, length);
                TextWidth width = Sixtyfourths(_probe.MeasureTextSize(run, 0f, MeasureMode.Undefined, 0f, MeasureMode.Undefined).x);
                _measured[(first, length)] = width;
                return width;
            }

            public static TextWidth Sixtyfourths(float units) => new(Mathf.Max(0, Mathf.RoundToInt(units * TextWidth.PerUnit)));
        }
    }
}
