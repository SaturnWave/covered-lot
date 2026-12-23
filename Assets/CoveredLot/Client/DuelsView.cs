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
    /// The duels' page in the design the user picked (docs/design-q198/pick/duel.html): the player's rating on a ticket with
    /// the plate that starts a duel laid over its foot, the plates that lead to a friend's duel and to the rating board, the
    /// results that wait for a rival, and the duels that are over. On a phone or a tall window all of it scrolls under the
    /// bar; on a square or a wide one what the player does stands at the left, and the duels that are over scroll at the
    /// right. When the server has no duel to give, a slip over the page says why.
    /// </summary>
    public sealed class DuelsView : DuelView<AppScreen.Duels>
    {
        /// <summary>How far to the left of the list its tickets' shadows are seen where the other pane stands there.</summary>
        private const float ShadowReach = 24f;

        private readonly PageScroll _scroll = new();

        /// <summary>The plate that starts a duel, made anew with the page.</summary>
        private Option<DuelStartPlate> _start;

        /// <summary>How far down the page the player was when they went on to one of its duels, to which they come back.</summary>
        private Option<float> _leftAt;

        public DuelsView(Navigator navigator, Ink ink, Action screenChanged)
            : base(navigator, ink, screenChanged, StyleNames.Duels) => Fit();

        private bool HasTwoPanes => Window.Ticket is TicketForm.Square or TicketForm.Wide;

        protected override void Open()
        {
            if (_leftAt.TryGet(out float place))
            {
                _scroll.ReturnTo(place);
            }
            else
            {
                _scroll.ScrollToTheTop();
            }

            _leftAt = Option.None<float>();
        }

        protected override void Fit() => _scroll.Reach(HasTwoPanes ? ShadowReach : Padding.Left.Value, Padding);

        protected override void Repad(SafeInsets insets) => Fit();

        protected override bool IsPrintedAlike(AppScreen.Duels before, AppScreen.Duels now) => ReferenceEquals(before.Page, now.Page);

        protected override void Print(AppScreen.Duels screen)
        {
            DuelsPicture duels = DuelsPicture.Of(screen);
            SetTitle(duels.Title);
            EnableInClassList(StyleNames.DuelsOpen, duels.Try.HasValue);
            EnableInClassList(StyleNames.DuelsUnsettled, !duels.IsSettled);
            EnableInClassList(StyleNames.DuelsNone, duels.Results.IsEmpty);

            Body.Clear();
            _scroll.Page.Clear();
            VisualElement act = ActOf(duels);
            if (HasTwoPanes)
            {
                Body.Add(act);
            }
            else
            {
                _scroll.Page.Add(act);
            }

            _scroll.Page.Add(ResultsOf(duels));
            Body.Add(_scroll);
        }

        protected override void Update(AppScreen.Duels screen)
        {
            DuelsPicture duels = DuelsPicture.Of(screen);
            if (_start.TryGet(out DuelStartPlate? start))
            {
                start.Word = duels.Plate;
                HoldWhileAsking(start, word => start.Word = word, duels.IsAsking, duels.AskingPlate);
            }

            ShowSlip(duels.Slip);
        }

        /// <summary>What the player does here: the rating with START A DUEL over its ticket's foot, the ways to other duels, and what waits.</summary>
        private VisualElement ActOf(DuelsPicture duels)
        {
            DuelStartPlate start = DuelStartPlate.In(Window, duels.PlateUnder, () => Do(Navigator.StartDuel));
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

        private void ShowDuel(DuelId duel)
        {
            float place = _scroll.Place;
            Do(() => Navigator.ShowDuel(duel));
            _leftAt = Navigator.Screen is AppScreen.DuelEnded ? Option.Some(place) : Option.None<float>();
        }

        private void Go(DuelWay way)
        {
            switch (way)
            {
                case DuelWay.PlayAFriend:
                    Do(Navigator.PlayAFriend);
                    break;
                case DuelWay.EnterACode:
                    Do(Navigator.EnterFriendCode);
                    break;
                case DuelWay.RatingBoard:
                    Do(Navigator.ShowRatingBoard);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(way), way, "No plate of the page leads there.");
            }
        }
    }
}
