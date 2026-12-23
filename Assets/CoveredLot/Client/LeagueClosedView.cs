using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// What a closed league period came to, shown once (Q188, Q199; docs/design-q198/pick/league.html, "closed"): the
    /// period's ticket with the player's place, points and days, and the tag it won hanging on the ticket by a rope over the
    /// dark ground, the largest thing on the screen. On a phone and a tall window it hangs under the ticket; on the others
    /// beside its words, from a stub that stands out of the ticket's head.
    /// </summary>
    public sealed class LeagueClosedView : PaperPage
    {
        private readonly PaperBar _bar;
        private readonly Action _goOn;
        private readonly VisualElement _page = Classed.Element(StyleNames.ClosedPage, PickingMode.Ignore);
        private Option<AppScreen.LeagueClosed> _shown;

        public LeagueClosedView(Navigator navigator, Ink ink, Action screenChanged)
            : base(ink, StyleNames.LeagueClosed)
        {
            _bar = new PaperBar(() =>
            {
                navigator.LeaveLeague();
                screenChanged();
            });
            _goOn = () =>
            {
                navigator.ShowPresentPeriod();
                screenChanged();
            };
            Column.Add(_bar);
            Column.Add(_page);
        }

        /// <summary>Whether the ticket lies across the window, its stub beside its words.</summary>
        private bool LiesAcross => Window.Ticket is TicketForm.Square or TicketForm.Wide;

        /// <summary>Shows this period's result.</summary>
        public void Show(AppScreen.LeagueClosed screen)
        {
            if (!_shown.TryGet(out AppScreen.LeagueClosed? shown) || !ReferenceEquals(shown, screen))
            {
                _shown = Option.Some(screen);
                Print(LeagueClosedPicture.Of(screen));
            }
        }

        internal override void Back() => _bar.Back();

        protected override void Reprint()
        {
            if (_shown.TryGet(out AppScreen.LeagueClosed? shown))
            {
                Print(LeagueClosedPicture.Of(shown));
            }
        }

        private void Print(LeagueClosedPicture closed)
        {
            _bar.Title = closed.Title;
            _page.Clear();
            _page.Add(TicketOf(closed));
            _page.Add(EndsOf(closed));
        }

        private VisualElement TicketOf(LeagueClosedPicture closed)
        {
            // The hole the tag hangs from is a point of the ticket, so that a turned ticket turns the tag with it.
            VisualElement hole = Classed.Element(StyleNames.ClosedHole, PickingMode.Ignore);
            HangingTag tag = TagOf(closed.Tag);
            tag.HangFrom(Vector2.zero);
            hole.Add(tag);
            return Classed.Box(StyleNames.ClosedTicket, PaperOf(closed), hole);
        }

        /// <summary>The ticket: what the player came to over their days, which a month's ticket leaves out, and where it lies across, the stub.</summary>
        private TicketPaper PaperOf(LeagueClosedPicture closed)
        {
            VisualElement cameTo = Classed.Box(
                StyleNames.ClosedCameTo,
                PaperText.Fitted(StyleNames.ClosedHeading, closed.Heading),
                Classed.Box(StyleNames.ClosedGot, LeaguePrint.Place(closed.Place), LeaguePrint.Points(closed.Points, closed.PointsWord)));
            var stubs = new List<VisualElement> { cameTo };
            VisualElement front = Classed.Box(StyleNames.ClosedFront, cameTo);
            if (closed.Days.TryGet(out LeagueDaysPicture? week))
            {
                VisualElement days = Classed.Box(StyleNames.ClosedDays, LeagueDays.Of(Ink, week));
                front.Add(days);
                stubs.Add(days);
            }
            else
            {
                cameTo.AddToClassList(StyleNames.ClosedAlone);
            }

            var paper = new TicketPaper(Ink, PaperCut.Large, StyleNames.ClosedPaper) { NotchesInside = false };
            paper.Add(front);
            if (LiesAcross)
            {
                VisualElement stub = Classed.Element(StyleNames.ClosedStub, PickingMode.Ignore);
                paper.Add(stub);
                stubs.Add(stub);
            }

            paper.MakeOf(stubs.ToArray());
            return paper;
        }

        /// <summary>The tag in its size for the window, a little steeper and on a longer rope over the larger windows' ground.</summary>
        private HangingTag TagOf(PlaceTagPicture tag)
        {
            float width = Window.Ticket switch
            {
                TicketForm.Phone => 236f,
                TicketForm.Split => 216f,
                TicketForm.Tall => 240f,
                TicketForm.Square => Window.FoldsAcrossTheMiddle ? 350f : 322f,
                TicketForm.Wide => 366f,
                _ => throw new ArgumentOutOfRangeException(nameof(tag), Window.Ticket, "The tag has no size for this ticket."),
            };
            return new HangingTag(Ink, tag, TagBehind.Ground, width, cord: LiesAcross ? 86f : 78f, turn: LiesAcross ? 2f : 3f);
        }

        /// <summary>The page's foot: until when the tag shows, and the plate that goes on to the present period.</summary>
        private VisualElement EndsOf(LeagueClosedPicture closed)
        {
            WordPlate plate = WordPlate.High(_goOn);
            plate.SetTone(PlateTone.Accent);
            plate.Word = closed.Plate;
            VisualElement until = Classed.Element(StyleNames.ClosedUntil, PickingMode.Ignore);
            if (closed.TagShows.TryGet(out string? sentence))
            {
                until.Add(PaperText.Sentence(StyleNames.ClosedSentence, sentence));
            }

            return Classed.Box(StyleNames.ClosedEnds, until, plate);
        }
    }
}
