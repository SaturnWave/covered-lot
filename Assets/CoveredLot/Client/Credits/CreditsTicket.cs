using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Credits
{
    /// <summary>
    /// The credits' ticket: the game's name, and its picture, a lot half of which is covered; who made it; and whose type and
    /// icons it has. On a phone and a tall window the lot lies between the name and the maker, past the paper's right edge. On a
    /// square and a wide window the ticket lies open, its words left of the fold and the lot right of it; held sideways, a
    /// square one's other fold runs along the tear line under the maker's name. The sheet has the sizes.
    /// </summary>
    internal sealed class CreditsTicket : VisualElement
    {
        /// <summary>The paper's room over the lot and under it, together: on a phone, and on a split screen or a tall window.</summary>
        private const float RoundTheLotOnAPhone = 42f;
        private const float RoundTheLot = 37f;

        private readonly Ink _ink;

        public CreditsTicket(Ink ink, CreditsPicture credits, WindowShape window)
        {
            _ink = ink;
            AddToClassList(StyleNames.CreditsTicket);
            pickingMode = PickingMode.Ignore;
            bool isOpen = window.Ticket is TicketForm.Square or TicketForm.Wide;
            var lot = new CreditsLot(ink, CreditsBoard.For(window), credits.CoverNumbers);
            VisualElement room = Classed.Element(StyleNames.CreditsRoom, PickingMode.Ignore);
            if (!isOpen)
            {
                KeepRoomFor(lot, room, window.Ticket == TicketForm.Phone ? RoundTheLotOnAPhone : RoundTheLot);
            }

            Add(PaperOf(credits, room, isOpen));

            // It runs past the paper's edge, so it lies beside the paper and not on it.
            Add(lot);
        }

        /// <summary>Keeps the lot's height free between the two names. In a window that has less, the lot is as much smaller.</summary>
        private static void KeepRoomFor(CreditsLot lot, VisualElement room, float roundIt)
        {
            float drawn = lot.Height + roundIt;
            room.style.height = drawn;
            room.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float share = room.layout.height / drawn;
                lot.style.scale = share < 0.99f ? new Scale(Vector2.one * share) : StyleKeyword.Null;
            });
        }

        private TicketPaper PaperOf(CreditsPicture credits, VisualElement room, bool isOpen)
        {
            VisualElement name = NameOf(credits, room);
            VisualElement type = ThanksFor(credits.Type);
            type.AddToClassList(StyleNames.CreditsType);
            Label engine = PaperText.Caption(credits.Engine);
            engine.AddToClassList(StyleNames.CreditsEngine);
            VisualElement thanks = Classed.Box(StyleNames.CreditsThanks, type, ThanksFor(credits.Icons), engine);

            var paper = new TicketPaper(_ink, PaperCut.Large, StyleNames.CreditsPaper) { NotchesInside = false };
            paper.Add(Classed.Box(StyleNames.CreditsWords, name, thanks));
            if (isOpen)
            {
                VisualElement underTheLot = Classed.Element(StyleNames.CreditsShow, PickingMode.Ignore);
                paper.Add(underTheLot);
                paper.MakeOf(name, thanks, underTheLot);
            }
            else
            {
                paper.MakeOf(name, thanks);
            }

            return paper;
        }

        /// <summary>The game's name as on the home screen, on paper; the lot's room; and the maker's name.</summary>
        private VisualElement NameOf(CreditsPicture credits, VisualElement room)
        {
            VisualElement logo = Classed.Box(
                StyleNames.CreditsLogo,
                PaperText.Print(StyleNames.CreditsCovered, credits.Name),
                new LotPlate(_ink));

            return Classed.Box(
                StyleNames.CreditsName,
                new Enlarged(logo, StyleNames.CreditsLogoSize),
                room,
                PaperText.Caption(credits.MakerHead),
                PaperText.Print(StyleNames.CreditsMaker, credits.Maker));
        }

        private static VisualElement ThanksFor(CreditPicture credit) => Classed.Box(
            StyleNames.CreditsOne,
            PaperText.Caption(credit.Heading),
            PaperText.Lines(StyleNames.CreditsLines, credit.Lines));
    }
}
