using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The first launch's code screen in the user's design (Covered Lot v2: the prototype's first launch): "COVERED LOT", a
    /// cream ticket turned a little, with its heading and number, a dashed line, "Type the tester code from your
    /// invitation.", six dark cells that show the code as the game reads it, a red caret under the next one, and the wrong
    /// code's line; and START. The code is typed into a field laid over the cells, invisible, so the device's keyboard types
    /// into it; Start hands what was typed to the navigator, as before. The field takes up to 24 characters, room for the
    /// owner's 16-character code with its spaces or dashes; past six the cells show the last six (Copy.CodeCells), so no
    /// character typed hides. Every edit takes the wrong-code line away, as the prototype's does.
    /// </summary>
    public sealed class FirstLaunchView : VisualElement
    {
        private const int MostTypedCharacters = 24;

        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly Action _screenChanged;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly TextField _code = new();
        private readonly List<CodeCell> _cells = new();
        private readonly Paragraph _notACode = new(Copy.NotATesterCode);

        public FirstLaunchView(Navigator navigator, Ink ink, Action screenChanged)
        {
            _navigator = navigator;
            _ink = ink;
            _screenChanged = screenChanged;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.FirstLaunch);
            pickingMode = PickingMode.Ignore;

            VisualElement title = Classed.Element(StyleNames.CodeTitle, PickingMode.Ignore);
            Label covered = Classed.Label(StyleNames.CodeTitle, PickingMode.Ignore);
            covered.text = Copy.TitleCovered;
            Label lot = Classed.Label(StyleNames.CodeTitle, PickingMode.Ignore);
            lot.text = Copy.TitleLot;
            lot.AddToClassList(StyleNames.TitleLot);
            title.Add(covered);
            title.Add(lot);
            _column.Add(title);

            var ticket = new PlateButton(chamfer: 14, depth: 0, null);
            ticket.SetTone(PlateTone.On);
            ticket.AddToClassList(StyleNames.Ticket);
            ticket.pickingMode = PickingMode.Ignore;
            VisualElement head = Classed.Element(StyleNames.TicketHead, PickingMode.Ignore);
            Label name = Classed.Label(StyleNames.TicketHead, PickingMode.Ignore);
            name.text = Copy.TicketHeading;
            Label number = Classed.Label(StyleNames.TicketNumber, PickingMode.Ignore);
            number.text = Copy.TicketNumber;
            head.Add(name);
            head.Add(number);
            ticket.Face.Add(head);
            ticket.Face.Add(new DashedRule(ink));
            var prompt = new Paragraph(Copy.TesterCodePrompt);
            prompt.AddToClassList(StyleNames.TicketPrompt);
            ticket.Face.Add(prompt);
            VisualElement cells = Classed.Element(StyleNames.CodeCells, PickingMode.Position);
            for (int index = 0; index < 6; index++)
            {
                var cell = new CodeCell(ink);
                _cells.Add(cell);
                cells.Add(cell);
            }

            _code.AddToClassList(StyleNames.CodeField);
            _code.maxLength = MostTypedCharacters;
            _code.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            _code.RegisterValueChangedCallback(_ => Edited());
            cells.Add(_code);
            ticket.Face.Add(cells);
            _notACode.AddToClassList(StyleNames.CodeError);
            ticket.Face.Add(_notACode);
            _column.Add(ticket);

            var start = new PlateButton(chamfer: 8, depth: 6, Submit);
            start.SetTone(PlateTone.Accent);
            start.AddToClassList(StyleNames.PlayButton);
            start.AddToClassList(StyleNames.Press5);
            Label startLabel = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            startLabel.text = Copy.Caps(Copy.Start);
            start.Face.Add(startLabel);
            _column.Add(start);

            Add(_backdrop);
            Add(_column);
            PaintCells();
        }

        /// <summary>The field the code is typed into.</summary>
        public TextField Code => _code;

        public void Pad(SafeInsets insets) => ScreenColumns.Pad(_column, insets);

        public void InkResolved() => _backdrop.Paint(_ink);

        public void Show(AppScreen.FirstLaunch screen)
        {
            ShowWrongCode(screen.AfterAWrongCode);
            PaintCells();
        }

        /// <summary>An edit of the code: the wrong-code line goes, as the prototype clears it on every change, and the cells show the code as it now reads.</summary>
        private void Edited()
        {
            ShowWrongCode(false);
            PaintCells();
        }

        private void ShowWrongCode(bool shown) => _notACode.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        private void PaintCells()
        {
            ReadOnlyArray<string> shown = Copy.CodeCells(_code.value ?? string.Empty);
            int caret = Copy.CodeCaret(_code.value ?? string.Empty);
            for (int index = 0; index < _cells.Count; index++)
            {
                _cells[index].Paint(shown[index], index == caret);
            }
        }

        private void Submit()
        {
            _navigator.EnterCode(_code.value);
            _screenChanged();
        }

        /// <summary>
        /// One cell of the code: a dark chamfered cell with the character in cream, and while it is next a red bar along its
        /// foot, the cell's chamfers cutting its ends, as the prototype's inset shadow is cut by the cell's clip.
        /// </summary>
        private sealed class CodeCell : VisualElement
        {
            private const float Chamfer = 5f;
            private const float CaretHeight = 4f;

            private readonly Ink _ink;
            private readonly Label _character = Classed.Label(StyleNames.CodeCell, PickingMode.Ignore);
            private readonly Vector2[] _corners = new Vector2[8];
            private readonly Vector2[] _caret = new Vector2[4];
            private bool _caretShown;

            public CodeCell(Ink ink)
            {
                _ink = ink;
                AddToClassList(StyleNames.CodeCell);
                pickingMode = PickingMode.Ignore;
                Add(_character);
                generateVisualContent += Draw;
            }

            public void Paint(string character, bool caret)
            {
                _character.text = character;
                _caretShown = caret;
                MarkDirtyRepaint();
            }

            private void Draw(MeshGenerationContext context)
            {
                if (!_ink.IsResolved)
                {
                    return;
                }

                float w = resolvedStyle.width;
                float h = resolvedStyle.height;
                Shapes.Octagon(_corners, 0f, 0f, w, h, Chamfer);
                Shapes.FillPolygon(context.painter2D, _corners, 8, Vector2.zero, _ink.CodeCell);
                if (_caretShown)
                {
                    float cut = Chamfer - CaretHeight;
                    _caret[0] = new Vector2(cut, h - CaretHeight);
                    _caret[1] = new Vector2(w - cut, h - CaretHeight);
                    _caret[2] = new Vector2(w - Chamfer, h);
                    _caret[3] = new Vector2(Chamfer, h);
                    Shapes.FillPolygon(context.painter2D, _caret, 4, Vector2.zero, _ink.Accent);
                }
            }
        }

        /// <summary>
        /// The ticket's dashed line, from edge to edge, dashed as the browser dashes a 2-unit border: 6-unit dashes, a dash
        /// at each end, and gaps as near 4 units as a whole number of dashes allows (Shapes.StrokeBorderDashes).
        /// </summary>
        private sealed class DashedRule : VisualElement
        {
            private const float Thickness = 2f;

            private readonly Ink _ink;

            public DashedRule(Ink ink)
            {
                _ink = ink;
                AddToClassList(StyleNames.TicketRule);
                pickingMode = PickingMode.Ignore;
                generateVisualContent += context =>
                {
                    if (!_ink.IsResolved)
                    {
                        return;
                    }

                    context.painter2D.strokeColor = _ink.TicketDash;
                    context.painter2D.lineWidth = Thickness;
                    Shapes.StrokeBorderDashes(context.painter2D, new Vector2(0f, Thickness / 2f), new Vector2(resolvedStyle.width, Thickness / 2f), Thickness);
                };
            }
        }
    }
}
