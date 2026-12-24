using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Tags
{
    /// <summary>
    /// The card that explains a kind of tag over the first lot that has one (Q230, Q234; docs/design-q198/pick/tag.html): a ticket
    /// with what the lot's tag says in large print, a small lot that shows it, the tag as the list has it, what it means, and GOT
    /// IT on the ticket's foot. The screen under it is dimmed; on a square or a wide window the tag's own row stays lit, at the
    /// head of the list, whose other rows the play screen takes away. The card takes every other press while it shows.
    /// </summary>
    internal sealed class NewTagCardView : VisualElement
    {
        /// <summary>The small lot is as wide as the plate under it.</summary>
        private const float LotWidth = 328f;
        private const float LotWidthOnATallWindow = 400f;

        private readonly Ink _ink;
        private readonly Action _read;

        /// <summary>The place of the lit row, over the list on the screen under the card.</summary>
        private readonly VisualElement _list = Classed.Element(StyleNames.Tags, PickingMode.Ignore);
        private readonly VisualElement _card = Classed.Element(StyleNames.SlipCard, PickingMode.Ignore);
        private Option<TagRow> _row = Option.None<TagRow>();
        private Option<Surroundings> _over = Option.None<Surroundings>();
        private WindowShape _shape = WindowShape.PhoneUpright;

        /// <param name="read">The player has read the card.</param>
        public NewTagCardView(Ink ink, Action read)
        {
            _ink = ink;
            _read = read;
            _list.AddToClassList(StyleNames.NewTagRow);
            AddToClassList(StyleNames.Slip);
            AddToClassList(StyleNames.NewTag);
            Add(new Dim());
            Add(_list);
            Add(_card);
            Shape(_shape);
            Hide();
        }

        /// <summary>The card that shows; None while none does.</summary>
        public Option<NewTagPicture> Shown { get; private set; }

        public bool IsShown => Shown.HasValue;

        /// <summary>Whether the window is square or wide, where the words stand beside the small lot and the list keeps its first row.</summary>
        private bool IsLarge => _shape.Ticket is TicketForm.Square or TicketForm.Wide;

        public void Show(NewTagPicture picture)
        {
            Shown = Option.Some(picture);
            Print(picture);
            style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            Shown = Option.None<NewTagPicture>();
            _row = Option.None<TagRow>();
            _list.Clear();
            _card.Clear();
            style.display = DisplayStyle.None;
        }

        public void Shape(WindowShape shape)
        {
            _shape = shape;
            PaperSize.SetOn(this, shape.Ticket);
            if (Shown.TryGet(out NewTagPicture? picture))
            {
                Print(picture);
            }
        }

        /// <summary>
        /// Stands the card where <see cref="NewTagPlace"/> has it, and the lit row at the head of the screen's list. The play screen
        /// calls it after each of its layouts, also while no card shows.
        /// </summary>
        /// <param name="screen">The play screen's size, which this view has too.</param>
        /// <param name="insets">What the display's bars and cutouts take of it.</param>
        /// <param name="list">The list of tags on it.</param>
        /// <param name="lot">The lot's band on it.</param>
        public void StandOver(PanelSize screen, SafeInsets insets, Rect list, PanelRect lot)
        {
            _over = Option.Some(new Surroundings(screen, insets, lot));
            _list.style.left = list.x;
            _list.style.top = list.y;
            _list.style.width = list.width;
            StandTheCard();
        }

        /// <summary>Android's Back over the level: what GOT IT does. Returns whether the card shows.</summary>
        internal bool Back()
        {
            if (!IsShown)
            {
                return false;
            }

            _read();

            return true;
        }

        /// <summary>The lit row may take more than one line, so the card follows it once it is laid out.</summary>
        private void StandTheCard()
        {
            if (!_over.TryGet(out Surroundings? over))
            {
                return;
            }

            Option<PanelRect> row = _row.TryGet(out TagRow? lit) ? StageBand.RectIn(this, lit) : Option.None<PanelRect>();
            NewTagPlace stands = NewTagPlace.For(_shape, over.Screen, over.Insets, row, over.Lot);
            _card.style.left = stands.Left.Value;
            _card.style.width = stands.Width.Value;
            _card.style.top = stands.Top.Value;
        }

        private void Print(NewTagPicture picture)
        {
            VisualElement print = Classed.Box(
                StyleNames.NewTagPart,
                PaperText.Print(StyleNames.SlipHeading, picture.Heading),
                PaperText.Lines(StyleNames.SlipSentence, picture.Title),
                new ClueWindow(_ink, picture),
                MeaningOf(picture));
            var sheet = new TicketPaper(_ink, PaperCut.Large, StyleNames.SlipSheet);
            sheet.Add(print);
            sheet.MakeOf(print);
            sheet.Add(new NewTagLotFigure(_ink, picture, _shape.Ticket == TicketForm.Tall ? LotWidthOnATallWindow : LotWidth));
            _card.Clear();
            _card.Add(sheet);
            _card.Add(Classed.Box(StyleNames.SlipPlates, GotIt(picture.Plate)));
            LightTheRow(picture.Row);
        }

        private static VisualElement MeaningOf(NewTagPicture picture)
        {
            VisualElement meaning = PaperText.Lines(StyleNames.NewTagMeaning, picture.Meaning);
            if (picture.MeaningIsInTwo)
            {
                meaning[meaning.childCount - 1].AddToClassList(StyleNames.NewTagSecond);
            }

            return meaning;
        }

        private WordPlate GotIt(string word)
        {
            WordPlate plate = WordPlate.High(_read);
            plate.SetTone(PlateTone.Accent);
            plate.Word = word;

            return plate;
        }

        private void LightTheRow(ClueRow row)
        {
            _list.Clear();
            _row = Option.None<TagRow>();
            if (IsLarge)
            {
                var lit = new TagRow(_ink, row);
                lit.RegisterCallback<GeometryChangedEvent>(_ => StandTheCard());
                _row = Option.Some(lit);
                _list.Add(lit);
            }
        }

        /// <summary>What the card stands over, as the play screen's last layout has it.</summary>
        private sealed class Surroundings
        {
            public Surroundings(PanelSize screen, SafeInsets insets, PanelRect lot)
            {
                Screen = screen;
                Insets = insets;
                Lot = lot;
            }

            public PanelSize Screen { get; }

            public SafeInsets Insets { get; }

            public PanelRect Lot { get; }
        }
    }
}
