using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// A ticket on the home screen (docs/design-q198/pick/home.html, "ticket"), to the Daily Lot's page or the duels': its
    /// name on one stub, what the player has there beyond the tear line, and how they stand with it, printed under the name
    /// where the ticket lies across and under the rest where it stands. It is printed anew whenever any of it changes. A press
    /// anywhere on it opens the page.
    /// </summary>
    public sealed class HomeTicket : VisualElement
    {
        private const int StarsToWin = 3;

        /// <summary>The stars' side and outline, as the design gives them beside the ticket's small print.</summary>
        private const float StarSize = 10f;
        private const float StarStroke = 1.8f;

        private readonly VisualElement _front;
        private readonly VisualElement _rest;

        private HomeTicket(Ink ink, string name, VisualElement printed, Action pressed)
        {
            AddToClassList(StyleNames.HomeTicket);
            AddToClassList(StyleNames.Pressable);
            this.AddManipulator(new Clickable(pressed));

            _front = Classed.Box(StyleNames.HomeTicketFront, PaperText.Print(StyleNames.HomeTicketName, name));
            _rest = Classed.Box(StyleNames.HomeTicketRest, printed);
            var paper = new TicketPaper(ink, PaperCut.Small, StyleNames.HomeTicketPaper);
            paper.Add(_front);
            paper.Add(_rest);
            paper.MakeOf(_front, _rest);
            Add(paper);
        }

        /// <summary>
        /// The Daily Lot's, beside the duels': the player's place in the week's league or, before they have one, the day's
        /// number, which leaves a ticket that stands the room for the day's lot in its corner until the first try has ended.
        /// </summary>
        public static HomeTicket OfTheDay(Ink ink, DailyTicketPicture ticket, TicketForm form, Action pressed)
        {
            bool liesAcross = LiesAcross(form);
            VisualElement printed = ticket.LeaguePlace.TryGet(out PlacePicture? place)
                ? Figure(place.Whole, PaperText.Caption(ticket.League), PaperText.Print(StyleNames.HomeTicketOf, place.Of))
                : TheDay(ticket);
            var made = new HomeTicket(ink, ticket.Name, printed, pressed);
            made.SayHowItStands(Standing(ticket.State, ticket.Stars), isCalm: !ticket.IsCovered, isUnderTheName: liesAcross);
            if (ticket.IsCovered && !ticket.LeaguePlace.HasValue && !liesAcross)
            {
                made.LayTheDaysLotOver(ink);
            }

            made.Pin(ticket.Badge);
            return made;
        }

        /// <summary>The duels', beside the Daily Lot's: what a duel is until the player has been on their page, and then their rating.</summary>
        public static HomeTicket OfTheDuels(Ink ink, DuelTicketPicture ticket, TicketForm form, Action pressed)
        {
            bool isRuled = !ticket.Rule.IsEmpty;
            VisualElement printed = isRuled ? PaperText.Lines(StyleNames.HomeTicketRule, ticket.Rule) : Figure(ticket.Rating, PaperText.Caption(ticket.RatingWord));
            var made = new HomeTicket(ink, ticket.Name, printed, pressed);
            made.EnableInClassList(StyleNames.HomeTicketRuled, isRuled);
            if (ticket.State.TryGet(out string? state))
            {
                made.SayHowItStands(Standing(state, Option.None<StarRating>()), isCalm: !ticket.AsksForThePlayer, isUnderTheName: LiesAcross(form));
            }

            made.Pin(ticket.Badge);
            return made;
        }

        /// <summary>
        /// The Daily Lot's for a player who has no duels, and so no league, with the room of the two: the day's number, and the
        /// day's lot running past the ticket's end until the first try has ended. It lies across where the two would stand, and on
        /// a wide window, and stands on a square one.
        /// </summary>
        public static HomeTicket Alone(Ink ink, DailyTicketPicture ticket, TicketForm form, Action pressed)
        {
            var made = new HomeTicket(ink, ticket.Name, TheDay(ticket), pressed);
            made.AddToClassList(StyleNames.HomeTicketAlone);
            made.SayHowItStands(Standing(ticket.State, ticket.Stars), isCalm: !ticket.IsCovered, isUnderTheName: form != TicketForm.Square);
            if (ticket.IsCovered)
            {
                made.LayTheDaysLotOver(ink);
            }

            made.Pin(ticket.Badge);
            return made;
        }

        /// <summary>Whether one of the two tickets lies across in this size of the tickets, rather than stands.</summary>
        private static bool LiesAcross(TicketForm form) => form is TicketForm.Square or TicketForm.Wide;

        private static Label TheDay(DailyTicketPicture ticket) => PaperText.Print(StyleNames.HomeTicketDay, ticket.DayOfMonth);

        /// <summary>A figure with the captions that say what it is, beside it or over it; a figure wider than its room is drawn smaller.</summary>
        private static VisualElement Figure(string number, params VisualElement[] captions) => Classed.Box(
            StyleNames.HomeTicketFigure,
            PaperText.Fitted(StyleNames.HomeTicketNumber, number),
            Classed.Box(StyleNames.HomeTicketCaptions, captions));

        /// <summary>How the player stands: its words, and after them the stars of a win.</summary>
        private static VisualElement Standing(string words, Option<StarRating> stars)
        {
            VisualElement standing = Classed.Box(StyleNames.HomeTicketState, PaperText.Print(StyleNames.HomeTicketWord, words));
            if (stars.TryGet(out StarRating won))
            {
                for (int place = 0; place < StarsToWin; place++)
                {
                    var star = new StarFigure(StarSize, StarStroke, LineJoin.Miter);
                    star.Show(won: place < (int)won);
                    standing.Add(star);
                }
            }

            return standing;
        }

        /// <param name="isCalm">Whether it asks nothing of the player, which prints it in ink rather than in red.</param>
        private void SayHowItStands(VisualElement standing, bool isCalm, bool isUnderTheName)
        {
            (isUnderTheName ? _front : _rest).Add(standing);
            EnableInClassList(StyleNames.HomeTicketCalm, isCalm);
        }

        private void LayTheDaysLotOver(Ink ink)
        {
            AddToClassList(StyleNames.HomeTicketCovered);
            Add(new CoveredLotFigure(ink));
        }

        /// <summary>Pins the badge of a page the player has not been on yet to the ticket's corner.</summary>
        private void Pin(Option<string> badge)
        {
            if (badge.TryGet(out string? word))
            {
                Add(PaperText.Print(StyleNames.HomeTicketBadge, word));
            }
        }
    }
}
