using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The choice of the player's sign over the dimmed league page (Q189, Q199; docs/design-q198/pick/league.html, "sign"):
    /// their name on a paper badge as the others of their group see it, and nine plates to press, the eight signs and none.
    /// The sign on the badge is the picked one, whose plate is cream; DONE keeps it. On a phone and a tall window the plates
    /// lie under the badge, and beside it on the others, where a sideways inner screen's fold runs between them and DONE.
    /// </summary>
    public sealed class SignsView : VisualElement
    {
        private const int InARow = 3;

        /// <summary>The design's space at the window's sides, over the display's insets.</summary>
        private const float Sides = 16f;
        private const float WideSides = 210f;

        /// <summary>Where the badge and the plates begin on an inner screen held sideways, so that DONE begins under its fold.</summary>
        private const float OverAFold = 68f;

        private readonly Ink _ink;
        private readonly Action<Option<PlayerSign>> _pick;
        private readonly Action _done;
        private readonly VisualElement _panes = Classed.Element(StyleNames.SignsPanes, PickingMode.Ignore);
        private readonly List<PlateButton> _plates = new();
        private WindowShape _window = WindowShape.PhoneUpright;
        private SafeInsets _insets;
        private Option<SignsPicture> _shown;

        /// <param name="pick">Picks a sign, or none.</param>
        /// <param name="done">Keeps the picked one.</param>
        public SignsView(Ink ink, Action<Option<PlayerSign>> pick, Action done)
        {
            _ink = ink;
            _pick = pick;
            _done = done;
            AddToClassList(StyleNames.Signs);
            style.display = DisplayStyle.None;
            Add(new Dim());
            Add(_panes);
        }

        /// <summary>The nine plates and DONE after them, while the choice shows.</summary>
        public IReadOnlyList<PlateButton> Plates => _plates;

        /// <summary>Shows this choice, or none.</summary>
        public void Show(Option<SignsPicture> signs)
        {
            _shown = signs;
            _panes.Clear();
            _plates.Clear();
            if (signs.TryGet(out SignsPicture? picture))
            {
                _panes.Add(BadgeOf(picture));
                _panes.Add(PicksOf(picture));
            }

            style.display = signs.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Shape(WindowShape window)
        {
            _window = window;
            PadPanes();
            Show(_shown);
        }

        public void Pad(SafeInsets insets)
        {
            _insets = insets;
            PadPanes();
        }

        private void PadPanes()
        {
            float sides = _window.Ticket == TicketForm.Wide ? WideSides : Sides;
            _panes.style.paddingTop = Mathf.Max(_insets.Top.Value, _window.FoldsAcrossTheMiddle ? OverAFold : 0f);
            _panes.style.paddingLeft = _insets.Left.Value + sides;
            _panes.style.paddingBottom = _insets.Bottom.Value;
            _panes.style.paddingRight = _insets.Right.Value + sides;
        }

        private VisualElement BadgeOf(SignsPicture signs)
        {
            VisualElement name = Classed.Element(StyleNames.SignsName, PickingMode.Ignore);
            foreach (string line in signs.Name)
            {
                name.Add(LeaguePrint.Fitted(StyleNames.SignsLine, line));
            }

            VisualElement named = Classed.Box(StyleNames.SignsNamed, name);
            if (signs.Tag.TryGet(out PlaceTagPicture? tag))
            {
                named.Add(new PlaceTag(tag, TagHeight));
            }

            VisualElement own = Classed.Element(StyleNames.SignsOwn, PickingMode.Ignore);
            if (signs.Sign.TryGet(out Icon sign))
            {
                own.Add(LeaguePrint.SignFigure(sign, OwnSize));
            }

            VisualElement part = Classed.Box(
                StyleNames.SignsPart,
                PaperText.Print(StyleNames.SignsHeading, signs.Heading),
                Classed.Box(StyleNames.SignsWho, own, named),
                PaperText.Print(StyleNames.SignsSeen, signs.SeenBy));
            var paper = new TicketPaper(_ink, PaperCut.Large, StyleNames.SignsBadge);
            paper.Add(part);
            paper.MakeOf(part);
            return paper;
        }

        private VisualElement PicksOf(SignsPicture signs)
        {
            VisualElement picks = Classed.Element(StyleNames.SignsPicks, PickingMode.Ignore);
            VisualElement row = picks;
            for (int index = 0; index < signs.Plates.Count; index++)
            {
                if (index % InARow == 0)
                {
                    row = Classed.Element(StyleNames.SignsRow, PickingMode.Ignore);
                    picks.Add(row);
                }

                row.Add(PlateOf(signs.Plates[index]));
            }

            WordPlate done = WordPlate.High(_done);
            done.SetTone(PlateTone.Accent);
            done.Word = signs.Done;
            _plates.Add(done);
            picks.Add(done);
            return picks;
        }

        private PlateButton PlateOf(SignPlatePicture picture)
        {
            var plate = new PlateButton(chamfer: 8, depth: 6, () => _pick(picture.Sign));
            plate.AddToClassList(StyleNames.SignsPick);
            plate.AddToClassList(StyleNames.Press5);
            plate.SetTone(picture.IsPicked ? PlateTone.On : PlateTone.Panel);
            plate.Face.Add(picture.Icon.TryGet(out Icon sign)
                ? LeaguePrint.SignFigure(sign, PickSize)
                : PaperText.Print(StyleNames.SignsNone, picture.Word));
            _plates.Add(plate);
            return plate;
        }

        private float OwnSize => BySize(phone: 104f, tall: 128f, square: 198f, wide: 236f);

        private float PickSize => BySize(phone: 42f, tall: 42f, square: 50f, wide: 58f);

        private float TagHeight => BySize(phone: 28f, tall: 28f, square: 30f, wide: 34f);

        private float BySize(float phone, float tall, float square, float wide) => _window.Ticket switch
        {
            TicketForm.Phone or TicketForm.Split => phone,
            TicketForm.Tall => tall,
            TicketForm.Square => square,
            TicketForm.Wide => wide,
            _ => throw new ArgumentOutOfRangeException(nameof(_window), _window.Ticket, "The badge has no size for this ticket."),
        };
    }
}
