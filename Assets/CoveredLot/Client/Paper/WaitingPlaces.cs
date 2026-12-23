using System;
using System.Linq;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The three places for the player's results that wait for a rival (docs/design-q198/pick/duel.html, ".halves"): their
    /// half of a duel, its other half torn off; a friend's ticket, still whole; and a dashed frame for each place that is
    /// free. A ticket opens its duel's own page.
    /// </summary>
    internal static class WaitingPlaces
    {
        /// <summary>A key's size and stroke, where it stands for the code on a friend's narrow ticket.</summary>
        private const float KeySize = 21f;
        private const float KeyStroke = 2.3f;

        /// <param name="show">Opens a duel's own page.</param>
        public static VisualElement Of(Ink ink, ReadOnlyArray<WaitingPlacePicture> places, Action<DuelId> show)
        {
            // A ticket with its code on it is half as wide again as a third of the row, so the code is printed only where the
            // others leave it that room; elsewhere a key says that the ticket has one.
            bool hasRoomForACode = places.OfType<WaitingPlacePicture.WithCode>().Count() == 1 && places.OfType<WaitingPlacePicture.Free>().Any();
            VisualElement row = Classed.Element(StyleNames.DuelPlaces, PickingMode.Ignore);
            row.EnableInClassList(StyleNames.DuelPlacesCoded, hasRoomForACode);
            foreach (WaitingPlacePicture place in places)
            {
                row.Add(place switch
                {
                    WaitingPlacePicture.Half half => HalfOf(ink, half, show),
                    WaitingPlacePicture.WithCode friend => FriendsTicket(ink, friend, hasRoomForACode, show),
                    WaitingPlacePicture.Free => new DashedPlace(ink),
                    _ => throw new ArgumentOutOfRangeException(nameof(places), "The page has no ticket for this place."),
                });
            }

            return row;
        }

        private static VisualElement HalfOf(Ink ink, WaitingPlacePicture.Half waiting, Action<DuelId> show)
        {
            var half = new TicketPaper(ink, PaperCut.Half, StyleNames.DuelHalf) { IsTornAtTheRight = true };
            half.Add(PrintOf(waiting.Try, isInFull: true));
            half.Add(PaperText.Caption(waiting.Under));
            half.MakeOf(half);
            Classed.OpenByAPress(half, () => show(waiting.Duel));
            return half;
        }

        private static VisualElement FriendsTicket(Ink ink, WaitingPlacePicture.WithCode waiting, bool showsTheCode, Action<DuelId> show)
        {
            VisualElement mine = Classed.Box(StyleNames.DuelFriendTry, PrintOf(waiting.Try, isInFull: showsTheCode), PaperText.Caption(waiting.Under));
            VisualElement code = showsTheCode
                ? PaperText.Lines(StyleNames.DuelFriendCode, new[] { waiting.CodeTop, waiting.CodeBottom })
                : Classed.Box(StyleNames.DuelFriendCode, new IconFigure(Icon.Key, KeySize, KeyStroke, IconStroke.Round));
            var ticket = new TicketPaper(ink, PaperCut.Half, StyleNames.DuelFriend);
            ticket.Add(mine);
            ticket.Add(code);
            ticket.MakeOf(mine, code);
            Classed.OpenByAPress(ticket, () => show(waiting.Duel));
            return ticket;
        }

        /// <summary>What the waiting try came to: its bays, with their word where the ticket has room for it, or two words under each other.</summary>
        private static VisualElement PrintOf(TryPicture waiting, bool isInFull)
        {
            switch (waiting)
            {
                case TryPicture.Bays bays:
                    VisualElement row = Classed.Box(StyleNames.DuelBays, PaperText.Print(StyleNames.DuelBaysFigure, bays.Figure));
                    if (isInFull)
                    {
                        row.Add(PaperText.Caption(bays.Word));
                    }

                    return row;
                case TryPicture.Words words:
                    return PaperText.Lines(StyleNames.DuelWords, new[] { words.Top, words.Bottom });
                default:
                    throw new ArgumentOutOfRangeException(nameof(waiting), "A waiting half has no print for this kind of try.");
            }
        }
    }
}
