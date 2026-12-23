using System;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The duels' page in the design the user picked (Q191 to Q197, Q199; docs/design-q198/pick/duel.html): the player's rating
    /// on a ticket with the plate that starts a duel laid over its foot, the plates that lead to a friend's duel and to the
    /// rating board, the results that wait for a rival, and the duels that are over. On a phone or a tall window all of it
    /// scrolls under the bar; on a square or a wide one what the player does stands at the left, and the duels that are over
    /// scroll at the right. When the server has no duel to give, a slip over the page says why.
    /// </summary>
    public sealed class DuelsView : PaperPage
    {
        /// <summary>How far to the left of the list its tickets' shadows are seen where the other pane stands there.</summary>
        private const float ShadowReach = 24f;

        private readonly Navigator _navigator;
        private readonly Action _screenChanged;
        private readonly PaperBar _bar;
        private readonly VisualElement _panes = Classed.Element(StyleNames.DuelsPanes, PickingMode.Ignore);
        private readonly PageScroll _scroll = new();
        private readonly SlipView _slip;
        private readonly AskingWord _asking;
        private Option<AppScreen.Duels> _shown;

        /// <summary>The plate that starts a duel, made anew with the page.</summary>
        private Option<DuelStartPlate> _start;

        public DuelsView(Navigator navigator, Ink ink, Action screenChanged)
            : base(ink, StyleNames.Duels)
        {
            _navigator = navigator;
            _screenChanged = screenChanged;
            _bar = new PaperBar(() => Do(navigator.LeaveDuels));
            _slip = new SlipView(ink, PressSlip);
            _asking = new AskingWord(this);

            // The page scrolls away under the bar, which takes the presses there: the sheet lays the later one on top.
            Column.Add(_panes);
            Column.Add(_bar);
            Add(_slip);
            Reach();
        }

        /// <summary>Shows the page as the navigator's screen has it now.</summary>
        public void Show(AppScreen.Duels screen)
        {
            Option<AppScreen.Duels> before = _shown;
            _shown = Option.Some(screen);
            if (before.TryGet(out AppScreen.Duels? shown) && ReferenceEquals(shown, screen))
            {
                return;
            }

            DuelsPicture picture = DuelsPicture.Of(screen);
            if (shown is null)
            {
                _scroll.ScrollToTheTop();
            }

            if (shown is null || !ReferenceEquals(shown.Page, screen.Page))
            {
                Print(picture);
            }

            ShowPlate(picture);
            _slip.Show(picture.Slip);
        }

        /// <summary>Another screen shows: the page begins at its top when the player is back on it, and says nothing more meanwhile.</summary>
        public void Leave()
        {
            _shown = Option.None<AppScreen.Duels>();
            _asking.Stop();
        }

        protected override void Reprint()
        {
            Reach();
            _slip.Shape(Window);
            if (_shown.TryGet(out AppScreen.Duels? shown))
            {
                DuelsPicture picture = DuelsPicture.Of(shown);
                Print(picture);
                ShowPlate(picture);
            }
        }

        protected override void Repad(SafeInsets insets) => Reach();

        private bool HasTwoPanes => Window.Ticket is TicketForm.Square or TicketForm.Wide;

        private void Reach() => _scroll.Reach(HasTwoPanes ? ShadowReach : Padding.Left.Value, Padding);

        private void Print(DuelsPicture duels)
        {
            _bar.Title = duels.Title;
            EnableInClassList(StyleNames.DuelsOpen, duels.Try.HasValue);
            EnableInClassList(StyleNames.DuelsUnsettled, !duels.IsSettled);
            EnableInClassList(StyleNames.DuelsNone, duels.Results.IsEmpty);

            _panes.Clear();
            _scroll.Page.Clear();
            VisualElement act = ActOf(duels);
            if (HasTwoPanes)
            {
                _panes.Add(act);
            }
            else
            {
                _scroll.Page.Add(act);
            }

            _scroll.Page.Add(ResultsOf(duels));
            _panes.Add(_scroll);
        }

        /// <summary>What the player does here: the rating with START A DUEL over its ticket's foot, the ways to other duels, and what waits.</summary>
        private VisualElement ActOf(DuelsPicture duels)
        {
            DuelStartPlate start = DuelStartPlate.In(Window, duels.PlateUnder, () => Do(_navigator.StartDuel));
            _start = Option.Some(start);
            return Classed.Box(
                StyleNames.DuelsAct,
                DuelRating.Of(Ink, duels, ShowDuel),
                start,
                DuelWayPlates.In(Window, duels, Go),
                Classed.Box(
                    StyleNames.DuelWaiting,
                    ListHead(duels.WaitingHeading, Option.Some(duels.WaitingCount)),
                    WaitingPlaces.Of(Ink, duels.Waiting, ShowDuel)));
        }

        private VisualElement ResultsOf(DuelsPicture duels)
        {
            VisualElement results = Classed.Box(StyleNames.DuelsResults, ListHead(duels.ResultsHeading, Option.None<string>()));
            results.Add(duels.Results.IsEmpty ? DuelBlank.Of(Ink, duels) : RowsOf(duels.Results));
            return results;
        }

        private VisualElement RowsOf(ReadOnlyArray<DuelRowPicture> duels)
        {
            VisualElement rows = Classed.Element(StyleNames.DuelRows, PickingMode.Ignore);
            foreach (DuelRowPicture duel in duels)
            {
                rows.Add(DuelRow.Of(Ink, duel, Window, ShowDuel));
            }

            // On a wide window the rows stand two by two and share its width: an odd one keeps to its half.
            rows.Add(Classed.Element(StyleNames.DuelRowFiller, PickingMode.Ignore));
            return rows;
        }

        private static VisualElement ListHead(string name, Option<string> count)
        {
            VisualElement head = Classed.Box(StyleNames.DuelListHead, PaperText.Print(StyleNames.DuelListName, name));
            if (count.TryGet(out string? filled))
            {
                head.Add(PaperText.Print(StyleNames.DuelListName, filled));
            }

            return head;
        }

        /// <summary>The plate stays down while the server is asked for a duel, and says so once that takes a while.</summary>
        private void ShowPlate(DuelsPicture duels)
        {
            if (!_start.TryGet(out DuelStartPlate? start))
            {
                return;
            }

            start.Word = duels.Plate;
            start.EnableInClassList(StyleNames.PlateAsking, duels.IsAsking);
            _asking.Stop();
            if (duels.IsAsking)
            {
                _asking.SayLater(() => start.Word = duels.AskingPlate);
            }
        }

        private void ShowDuel(DuelId duel) => Do(() => _navigator.ShowDuel(duel));

        private void Go(DuelWay way)
        {
            switch (way)
            {
                case DuelWay.PlayAFriend:
                    Do(_navigator.PlayAFriend);
                    break;
                case DuelWay.EnterACode:
                    Do(_navigator.EnterFriendCode);
                    break;
                case DuelWay.RatingBoard:
                    Do(_navigator.ShowRatingBoard);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(way), way, "No plate of the page leads there.");
            }
        }

        /// <summary>Does what the slip's plate says: asks for a duel once more, goes to a friend's code, or puts the slip away.</summary>
        private void PressSlip(SlipAct act)
        {
            switch (act)
            {
                case SlipAct.TryAgain:
                    Do(_navigator.StartDuel);
                    break;
                case SlipAct.EnterCode:
                    Do(_navigator.EnterFriendCode);
                    break;
                case SlipAct.Back:
                    Do(_navigator.CloseDuelNotice);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The page's slip has no such plate.");
            }
        }

        private void Do(Action step)
        {
            step();
            _screenChanged();
        }
    }
}
