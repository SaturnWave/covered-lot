using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A question or a message on a paper ticket of its own, over the dimmed screen (docs/design-q198/pick/a.css, "The
    /// slip"): its small red heading, its sentence, the lines under it, and its plates on the ticket's foot, the main one first.
    /// It covers its screen, takes every press while it shows, and tells the screen what the pressed plate does.
    /// </summary>
    public sealed class SlipView : VisualElement
    {
        /// <summary>The icon before a plate's word: its size on the main plate and on the others, and its stroke on its 24-unit square.</summary>
        private const float MainIconSize = 24f;
        private const float OtherIconSize = 20f;
        private const float IconStrokeWidth = 2.3f;

        private readonly Ink _ink;
        private readonly Action<SlipAct> _pressed;
        private readonly VisualElement _card = Classed.Element(StyleNames.SlipCard, PickingMode.Ignore);
        private Option<SlipPicture> _shown;
        private WindowShape _shape = WindowShape.PhoneUpright;

        public SlipView(Ink ink, Action<SlipAct> pressed)
        {
            _ink = ink;
            _pressed = pressed;
            AddToClassList(StyleNames.Slip);
            style.display = DisplayStyle.None;
            PaperSize.SetOn(this, _shape.Ticket);
            Add(new Dim());
            Add(_card);
        }

        /// <summary>Shows this slip, or none.</summary>
        public void Show(Option<SlipPicture> slip)
        {
            _shown = slip;
            _card.Clear();
            if (slip.TryGet(out SlipPicture? picture))
            {
                Build(picture);
            }

            style.display = slip.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        /// Lays the slip out for the window: on a foldable's inner screen held sideways it stands above the middle, so that
        /// its plates begin under the fold.
        /// </summary>
        public void Shape(WindowShape shape)
        {
            _shape = shape;
            PaperSize.SetOn(this, shape.Ticket);
            EnableInClassList(StyleNames.SlipRaised, shape.FoldsAcrossTheMiddle);
            Show(_shown);
        }

        private void Build(SlipPicture slip)
        {
            VisualElement print = Classed.Element(StyleNames.SlipPart, PickingMode.Ignore);
            Label heading = Classed.Label(StyleNames.SlipHeading, PickingMode.Ignore);
            heading.text = slip.Heading;
            print.Add(heading);
            VisualElement sentence = PaperText.Lines(StyleNames.SlipSentence, slip.Sentence);
            sentence.EnableInClassList(StyleNames.SlipTwo, slip.Sentence.Count > 1);
            print.Add(sentence);
            for (int line = 0; line < slip.Lines.Count; line++)
            {
                VisualElement under = PaperText.Sentence(StyleNames.SlipLine, slip.Lines[line]);
                under.EnableInClassList(StyleNames.SlipLineNext, line > 0);
                print.Add(under);
            }

            var sheet = new TicketPaper(_ink, PaperCut.Large, StyleNames.SlipSheet) { Foot = PaperEdge.Square };
            sheet.Add(print);
            sheet.MakeOf(print);
            _card.Add(sheet);
            _card.Add(PlatesOf(slip));
        }

        private VisualElement PlatesOf(SlipPicture slip)
        {
            VisualElement plates = Classed.Element(StyleNames.SlipPlates, PickingMode.Ignore);
            foreach (SlipPlate plate in slip.Plates)
            {
                PlateButton button = PlateOf(plate);
                if (plate.Look != SlipPlateLook.Quiet && plates.childCount > 0)
                {
                    button.AddToClassList(StyleNames.SlipNext);
                }

                plates.Add(button);
            }

            // Alone on an inner screen held upright, a plate keeps to the half that the main one has, clear of the fold.
            if (plates.childCount == 1 && _shape.FoldsDownTheMiddle)
            {
                plates[0].AddToClassList(StyleNames.SlipAlone);
            }

            return plates;
        }

        private PlateButton PlateOf(SlipPlate plate) => plate.Look switch
        {
            SlipPlateLook.Main => MainPlate(plate),
            SlipPlateLook.Plain => PlainPlate(plate),
            SlipPlateLook.Quiet => QuietPlate(plate),
            _ => throw new ArgumentOutOfRangeException(nameof(plate), plate.Look, "A slip has no plate of this look."),
        };

        private WordPlate MainPlate(SlipPlate plate)
        {
            WordPlate main = WordPlate.High(() => _pressed(plate.Act));
            main.SetTone(PlateTone.Accent);
            main.Word = plate.Text;
            main.EnableInClassList(StyleNames.SlipLeaving, plate.Act == SlipAct.KeepPlaying);
            SetIcon(main, plate, MainIconSize);
            return main;
        }

        /// <summary>A dark plate: as high as the main one beside it on a square or a wide window, and lower under it on the others.</summary>
        private WordPlate PlainPlate(SlipPlate plate)
        {
            bool isBeside = _shape.Ticket is TicketForm.Square or TicketForm.Wide;
            WordPlate plain = isBeside ? WordPlate.High(() => _pressed(plate.Act)) : WordPlate.Lesser(() => _pressed(plate.Act));
            plain.SetTone(PlateTone.Dark);
            plain.AddToClassList(StyleNames.SlipOther);
            plain.Word = plate.Text;
            SetIcon(plain, plate, OtherIconSize);
            return plain;
        }

        private static void SetIcon(WordPlate button, SlipPlate plate, float size)
        {
            if (plate.Icon.TryGet(out Icon icon))
            {
                button.AddToClassList(StyleNames.SlipIcon);
                button.Face.Insert(0, new IconFigure(icon, size, IconStrokeWidth, IconStroke.Round));
            }
        }

        /// <summary>The way out that cannot be taken back: a plate darker than the others, its small word over what it comes to.</summary>
        private PlateButton QuietPlate(SlipPlate plate)
        {
            var quiet = new PlateButton(chamfer: 8, depth: 7, () => _pressed(plate.Act));
            quiet.SetTone(PlateTone.Panel);
            quiet.AddToClassList(StyleNames.SlipQuiet);
            quiet.AddToClassList(StyleNames.Press6);
            Label word = Classed.Label(StyleNames.SlipQuietWord, PickingMode.Ignore);
            word.text = plate.Text;
            quiet.Face.Add(word);
            if (plate.Under.TryGet(out string? under))
            {
                Label line = Classed.Label(StyleNames.SlipQuietLine, PickingMode.Ignore);
                line.text = under;
                quiet.Face.Add(line);
            }

            return quiet;
        }
    }
}
