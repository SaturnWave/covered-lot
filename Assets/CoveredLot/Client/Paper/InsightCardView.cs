using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The card that teaches Insight over the level it is due on (Q105, Q124, Q229; docs/design-q198/pick/insight.html): a slip with
    /// what Insight does, a piece half out from under its tarp, and TRY IT and NOT NOW on the ticket's foot. The screen under it
    /// is dimmed but for INSIGHT itself, with the charges the player now holds, and a press there does what TRY IT does. It takes
    /// every other press while it shows.
    /// </summary>
    internal sealed class InsightCardView : VisualElement
    {
        private readonly Ink _ink;
        private readonly Action<SlipAct> _pressed;

        /// <summary>INSIGHT again, over the dim and over the screen's own.</summary>
        private readonly InsightColumn _lit;
        private readonly VisualElement _card = Classed.Element(StyleNames.SlipCard, PickingMode.Ignore);
        private WindowShape _shape = WindowShape.PhoneUpright;

        /// <summary>Whether the window is large, square or wide, where the picture stands beside the words.</summary>
        private bool IsLarge => _shape.Ticket is TicketForm.Square or TicketForm.Wide;

        /// <summary>Whether the plates stand side by side: on every window but a phone's.</summary>
        private bool PlatesStandAbreast => _shape.Ticket != TicketForm.Phone;

        public InsightCardView(Ink ink, Action<SlipAct> pressed)
        {
            _ink = ink;
            _pressed = pressed;
            _lit = new InsightColumn(() => pressed(SlipAct.LiftACover));
            _lit.AddToClassList(StyleNames.InsightLit);
            AddToClassList(StyleNames.Slip);
            AddToClassList(StyleNames.InsightCard);
            Add(new Dim());
            Add(_lit);
            Add(_card);
            Shape(_shape);
            Hide();
        }

        public bool IsShown { get; private set; }

        /// <param name="insight">INSIGHT as the screen shows it now.</param>
        public void Show(InsightPlatePicture insight)
        {
            IsShown = true;
            _lit.Paint(insight, isPicking: false);
            Print();
            style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            IsShown = false;
            _card.Clear();
            style.display = DisplayStyle.None;
        }

        public void Shape(WindowShape shape)
        {
            _shape = shape;
            PaperSize.SetOn(this, shape.Ticket);
            EnableInClassList(StyleNames.InsightAbreast, PlatesStandAbreast);
            if (IsShown)
            {
                Print();
            }
        }

        /// <summary>
        /// Stands the card where <see cref="InsightCardPlace"/> has it, and the lit INSIGHT over the screen's own. The play screen
        /// calls it after each of its layouts, also while the card does not show.
        /// </summary>
        /// <param name="column">The play screen's column, which fills the screen as this view does.</param>
        /// <param name="insight">INSIGHT in it.</param>
        /// <param name="lot">The lot's band in it.</param>
        public void StandBeside(VisualElement column, InsightColumn insight, PanelRect lot)
        {
            if (!StageBand.PlaceIn(column, insight).TryGet(out Rect place) || !StageBand.RectIn(column, insight.Plate).TryGet(out PanelRect plate))
            {
                // A level without covers has no INSIGHT, and so no card either.
                return;
            }

            _lit.style.left = place.x;
            _lit.style.top = place.y;
            var screen = new PanelSize(
                new HorizontalPanelUnits(Mathf.FloorToInt(column.layout.width)),
                new VerticalPanelUnits(Mathf.FloorToInt(column.layout.height)));
            InsightCardPlace stands = InsightCardPlace.For(_shape, screen, plate, lot);
            _card.style.left = stands.Left.Value;
            _card.style.width = stands.Width.Value;
            _card.style.bottom = screen.Height.Value - stands.Foot.Value;
        }

        /// <summary>Android's Back over the level: what NOT NOW does. Returns whether the card shows.</summary>
        internal bool Back()
        {
            if (!IsShown)
            {
                return false;
            }

            _pressed(SlipAct.Back);

            return true;
        }

        private void Print()
        {
            InsightCardPicture picture = InsightCardPicture.WhenTaught;
            Paragraph held = PaperText.Sentence(StyleNames.SlipLine, picture.Lines[0]);
            held.AddToClassList(StyleNames.PaperBold);
            Paragraph earned = PaperText.Balanced(StyleNames.SlipLine, picture.Lines[1]);
            earned.AddToClassList(StyleNames.SlipLineNext);
            VisualElement print = Classed.Box(
                StyleNames.InsightPart,
                Classed.Box(
                    StyleNames.InsightHeading,
                    new IconFigure(Icon.Eye, IsLarge ? 24f : 19f, 2.6f, IconStroke.Round),
                    PaperText.Print(StyleNames.SlipHeading, picture.Heading)),
                PaperText.Balanced(StyleNames.SlipSentence, picture.Sentence),
                new HalfCoveredFigure(_ink),
                held,
                earned);
            var sheet = new TicketPaper(_ink, PaperCut.Large, StyleNames.SlipSheet) { Foot = PaperEdge.Square };
            sheet.Add(print);
            sheet.MakeOf(print);
            _card.Clear();
            _card.Add(sheet);
            _card.Add(PlatesOf(picture));
        }

        private VisualElement PlatesOf(InsightCardPicture picture)
        {
            WordPlate notNow = SlipPlates.Plain(picture.Plates[1], PlatesStandAbreast, _pressed);
            notNow.AddToClassList(StyleNames.SlipNext);

            return Classed.Box(StyleNames.SlipPlates, SlipPlates.Main(picture.Plates[0], _pressed), notNow);
        }
    }
}
