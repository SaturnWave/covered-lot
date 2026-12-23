using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The home's ticket to the Daily Lot's page (docs/design-q198/pick/home.html): the name and how the player stands with
    /// the day's lot, their place in the week's league or, before they have one, the day's number, and the day's lot under its
    /// tarp until the first try has ended. It is the design's one ticket with the room of two, as the duels' is not in the
    /// game yet. It lies across, the name and the standing beside the place or the number; on a square window it stands, the
    /// standing under them. A press anywhere on it opens the page.
    /// </summary>
    public sealed class HomeTicket : VisualElement
    {
        private const int StarsToWin = 3;

        /// <summary>The stars' side and outline, as the design gives them beside the ticket's small print.</summary>
        private const float StarSize = 10f;
        private const float StarStroke = 1.8f;

        private readonly Action _pressed;
        private readonly VisualElement _front = Classed.Element(StyleNames.HomeTicketFront, PickingMode.Ignore);
        private readonly VisualElement _rest = Classed.Element(StyleNames.HomeTicketRest, PickingMode.Ignore);
        private readonly Label _name = Classed.Label(StyleNames.HomeTicketName, PickingMode.Ignore);

        /// <summary>How the player stands with the day's lot: its words, and the stars of a win.</summary>
        private readonly VisualElement _standing = Classed.Element(StyleNames.HomeTicketState, PickingMode.Ignore);
        private readonly Label _words = Classed.Label(StyleNames.HomeTicketWord, PickingMode.Ignore);
        private readonly StarFigure[] _stars = new StarFigure[StarsToWin];
        private readonly Label _day = Classed.Label(StyleNames.HomeTicketDay, PickingMode.Ignore);

        /// <summary>The player's place in the week's league, under what it is and of how many.</summary>
        private readonly VisualElement _league = Classed.Element(StyleNames.HomeTicketLeague, PickingMode.Ignore);
        private readonly Label _badge = Classed.Label(StyleNames.HomeTicketBadge, PickingMode.Ignore);

        /// <param name="pressed">What a press on the ticket does: open the Daily Lot's page.</param>
        public HomeTicket(Ink ink, Action pressed)
        {
            _pressed = pressed;
            AddToClassList(StyleNames.HomeTicket);
            AddToClassList(StyleNames.Pressable);
            this.AddManipulator(new Clickable(pressed));

            _standing.Add(_words);
            for (int place = 0; place < _stars.Length; place++)
            {
                _stars[place] = new StarFigure(StarSize, StarStroke, LineJoin.Miter);
                _standing.Add(_stars[place]);
            }

            _front.Add(_name);
            _rest.Add(_day);
            _rest.Add(_league);
            var paper = new TicketPaper(ink, PaperCut.Small, StyleNames.HomeTicketPaper);
            paper.Add(_front);
            paper.Add(_rest);
            paper.MakeOf(_front, _rest);
            Add(paper);
            Add(new CoveredLotFigure(ink));
            Add(_badge);
            Lay(TicketForm.Phone);
        }

        /// <summary>Lays the ticket out for this size of the tickets: on a square window the standing is printed under the day.</summary>
        public void Lay(TicketForm form) => (form == TicketForm.Square ? _rest : _front).Add(_standing);

        public void Show(DailyTicketPicture ticket)
        {
            EnableInClassList(StyleNames.HomeTicketPlayed, !ticket.IsCovered);
            _name.text = ticket.Name;
            ShowPlaceOrDay(ticket);
            _words.text = ticket.State;
            ShowStars(ticket.Stars);
            bool isNew = ticket.Badge.TryGet(out string? badge);
            _badge.text = badge ?? string.Empty;
            _badge.style.display = isNew ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Does what a press does, as the development builds' captures run presses the ticket.</summary>
        internal void ScriptPress() => _pressed();

        private void ShowPlaceOrDay(DailyTicketPicture ticket)
        {
            _league.Clear();
            bool hasPlace = ticket.LeaguePlace.TryGet(out PlacePicture? place);
            if (place is not null)
            {
                _league.Add(Classed.Box(StyleNames.HomeTicketCaptions, PaperText.Caption(ticket.League), PaperText.Caption(place.Of)));
                var whole = new FittedLabel(StyleNames.HomeTicketPlace);
                whole.Show(place.Whole);
                _league.Add(whole);
            }

            _day.text = ticket.DayOfMonth;
            _league.style.display = hasPlace ? DisplayStyle.Flex : DisplayStyle.None;
            _day.style.display = hasPlace ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void ShowStars(Option<StarRating> stars)
        {
            bool isWon = stars.TryGet(out StarRating rating);
            for (int place = 0; place < _stars.Length; place++)
            {
                _stars[place].Show(won: isWon && place < (int)rating);
                _stars[place].style.display = isWon ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
