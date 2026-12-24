using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The slip over a duel's page that offers the ready-made lines (Q232; docs/design-q198/pick/result.html, the state
    /// "lines"): whom they are for, and a rubber stamp for each. One press says the line. Its stamp then stays down until the
    /// server has answered, and nothing on the slip takes a press, as a line on its way cannot be called back.
    /// </summary>
    internal sealed class LinesSlipView : VisualElement
    {
        private readonly Ink _ink;
        private readonly Action<DuelLine> _say;
        private readonly Action<SlipAct> _pressed;
        private readonly VisualElement _card = Classed.Element(StyleNames.SlipCard, PickingMode.Ignore);
        private readonly PageTimer _asking;
        private Option<LinesSlipPicture> _shown;
        private WindowShape _shape = WindowShape.PhoneUpright;

        /// <param name="ink">The design's colours.</param>
        /// <param name="say">Says the line of the pressed stamp.</param>
        /// <param name="pressed">Does what the slip's plate says.</param>
        public LinesSlipView(Ink ink, Action<DuelLine> say, Action<SlipAct> pressed)
        {
            _ink = ink;
            _say = say;
            _pressed = pressed;
            _asking = PageTimer.ForTheAskingWord(this);
            AddToClassList(StyleNames.Slip);
            AddToClassList(StyleNames.LinesSlip);
            style.display = DisplayStyle.None;
            PaperSize.SetOn(this, _shape.Ticket);
            Add(new Dim());
            Add(_card);
        }

        private bool IsLarge => _shape.Ticket is TicketForm.Square or TicketForm.Wide;

        /// <summary>Shows this slip, or none.</summary>
        public void Show(Option<LinesSlipPicture> slip)
        {
            _asking.Stop();
            _shown = slip;
            _card.Clear();
            if (slip.TryGet(out LinesSlipPicture? picture))
            {
                Build(picture);
            }

            style.display = slip.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Lays the slip out for the window: two stamps in a row, or three on a wide one and where a fold runs across the middle, between the rows.</summary>
        public void Shape(WindowShape shape)
        {
            _shape = shape;
            PaperSize.SetOn(this, shape.Ticket);
            EnableInClassList(StyleNames.LinesAbreast, shape.Ticket == TicketForm.Wide || shape.FoldsAcrossTheMiddle);
            Show(_shown);
        }

        private void Build(LinesSlipPicture slip)
        {
            VisualElement print = Classed.Box(
                StyleNames.SlipPart,
                PaperText.Print(StyleNames.SlipHeading, slip.Heading),
                PaperText.Balanced(StyleNames.SlipSentence, slip.Sentence),
                StampsOf(slip));
            var sheet = new TicketPaper(_ink, PaperCut.Large, StyleNames.SlipSheet) { Foot = PaperEdge.Square };
            sheet.Add(print);
            sheet.MakeOf(print);
            WordPlate wayBack = SlipPlates.Plain(slip.WayBack, IsLarge, _pressed);
            if (slip.Sending.HasValue)
            {
                wayBack.TakeNoPress();
            }

            _card.Add(sheet);
            _card.Add(Classed.Box(StyleNames.SlipPlates, wayBack));
        }

        private VisualElement StampsOf(LinesSlipPicture slip)
        {
            VisualElement stamps = Classed.Box(StyleNames.LinesStamps);
            foreach (LinePicture line in slip.Lines)
            {
                var stamp = new RubberStamp(_ink, () => _say(line.Line));
                stamp.Say(line.Words);
                if (slip.Sending.HasValue)
                {
                    stamp.pickingMode = PickingMode.Ignore;
                }

                if (slip.Sending == Option.Some(line.Line))
                {
                    stamp.AddToClassList(StyleNames.PlateAsking);
                    _asking.SayLater(() => stamp.Say(slip.AskingWords));
                }

                stamps.Add(stamp);
            }

            return stamps;
        }
    }
}
