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
    /// The league's page in the design the user picked (Q184 to Q190, Q199; docs/design-q198/pick/league.html): Back and the
    /// page's name, the tabs of the week and the month over the sheet with the table, and on a square or a wide window the
    /// player's own ticket beside it. Before the player's first Daily Lot of a period the sheet says what starts it. While
    /// the server is asked for a table the phone has none of, the sheet is blank, and says so once the answer takes a while;
    /// when none comes, a slip over the page says it. A press on the player's row opens the choice of their sign over the page.
    /// </summary>
    public sealed class LeagueView : PaperPage
    {
        /// <summary>How long the server may take before the sheet says it is being asked: an answer sooner than this needs no word.</summary>
        private const long AskingWordAfterMs = 800;

        private readonly Navigator _navigator;
        private readonly Action _screenChanged;
        private readonly PaperBar _bar;
        private readonly PaperTab _week;
        private readonly PaperTab _month;

        /// <summary>The player's own ticket, where the window has room for it, and the pane with the tabs and the sheet.</summary>
        private readonly VisualElement _panes = Classed.Element(StyleNames.LeaguePanes, PickingMode.Ignore);
        private readonly VisualElement _pane = Classed.Element(StyleNames.LeaguePane, PickingMode.Ignore);
        private readonly VisualElement _tabs = Classed.Element(StyleNames.LeagueTabs, PickingMode.Ignore);
        private readonly SlipView _slip;
        private Option<AppScreen.League> _shown;
        private Option<IVisualElementScheduledItem> _askingWord;

        public LeagueView(Navigator navigator, Ink ink, Action screenChanged)
            : base(ink, StyleNames.League)
        {
            _navigator = navigator;
            _screenChanged = screenChanged;
            _bar = new PaperBar(() => Do(navigator.LeaveLeague));
            _week = new PaperTab(ink, () => Do(() => navigator.ShowLeague(LeagueKind.Weekly)));
            _month = new PaperTab(ink, () => Do(() => navigator.ShowLeague(LeagueKind.Monthly)));
            _tabs.Add(_week);
            _tabs.Add(_month);
            List = new LeagueList(ink, () => Do(navigator.ChooseSign));
            _slip = new SlipView(ink, PressSlip);
            Signs = new SignsView(ink, sign => Do(() => navigator.PickSign(sign)), () => Do(navigator.KeepSign));
            Column.Add(_bar);
            Column.Add(_panes);
            Add(_slip);
            Add(Signs);
            List.Reach(Padding, Window);
        }

        /// <summary>The table's list, which is on the page while the page has a table.</summary>
        public LeagueList List { get; }

        /// <summary>The choice of the player's sign, over the page while they choose.</summary>
        public SignsView Signs { get; }

        /// <summary>Shows the page as the navigator's screen has it now.</summary>
        public void Show(AppScreen.League screen)
        {
            Option<AppScreen.League> before = _shown;
            _shown = Option.Some(screen);
            if (before.TryGet(out AppScreen.League? shown) && ReferenceEquals(shown, screen))
            {
                return;
            }

            LeaguePicture picture = LeaguePicture.Of(screen);
            if (shown is null || !ReferenceEquals(shown.Page, screen.Page))
            {
                if (shown is null || shown.Page.Span != screen.Page.Span)
                {
                    List.ScrollToTheTop();
                }

                Print(picture);
            }

            _slip.Show(picture.Slip);
            Signs.Show(picture.Signs);
        }

        /// <summary>Another screen shows: the page begins at its top when the player is back on it, and says nothing more meanwhile.</summary>
        public void Leave()
        {
            _shown = Option.None<AppScreen.League>();
            StopTheAskingWord();
        }

        protected override void Reprint()
        {
            List.Reach(Padding, Window);
            _slip.Shape(Window);
            Signs.Shape(Window);
            if (_shown.TryGet(out AppScreen.League? shown))
            {
                Print(LeaguePicture.Of(shown));
            }
        }

        protected override void Repad(SafeInsets insets)
        {
            List.Reach(Padding, Window);
            Signs.Pad(insets);
        }

        private void Print(LeaguePicture league)
        {
            _bar.Title = league.Title;
            _week.Word = league.WeekTab;
            _month.Word = league.MonthTab;
            _week.IsOn = league.Kind == LeagueKind.Weekly;
            _month.IsOn = league.Kind == LeagueKind.Monthly;
            EnableInClassList(StyleNames.LeagueMonth, league.Kind == LeagueKind.Monthly);
            EnableInClassList(StyleNames.LeagueToStart, league.Body is LeagueBodyPicture.Start);
            _panes.Clear();
            if (Window.Ticket is TicketForm.Square or TicketForm.Wide)
            {
                _panes.Add(league.Body is LeagueBodyPicture.Table table
                    ? LeagueTicket.Of(Ink, league, table.Group.You, Window)
                    : LeagueTicket.WithoutAPlace(Ink, league, Window));
            }

            // The sheet lies over the tabs, whose feet run on behind its head.
            _pane.Clear();
            _pane.Add(_tabs);
            _pane.Add(SheetOf(league));
            _panes.Add(_pane);
        }

        private VisualElement SheetOf(LeaguePicture league)
        {
            StopTheAskingWord();
            switch (league.Body)
            {
                case LeagueBodyPicture.Table table:
                    List.Show(league, table.Group, Window);
                    return List;
                case LeagueBodyPicture.Start start:
                    return LeagueStart.Waiting(Ink, league, start.Waiting, Window, () => Do(_navigator.ShowDailyFromLeague));
                case LeagueBodyPicture.Asking asking:
                    LeagueStart blank = LeagueStart.Blank(Ink, league, Window);
                    _askingWord = Option.Some(schedule.Execute(() => blank.AddWord(asking.OneMoment)).StartingIn(AskingWordAfterMs));
                    return blank;
                case LeagueBodyPicture.Empty:
                    return LeagueStart.Blank(Ink, league, Window);
                default:
                    throw new ArgumentOutOfRangeException(nameof(league), "The league's page has no sheet for this.");
            }
        }

        private void StopTheAskingWord()
        {
            if (_askingWord.TryGet(out IVisualElementScheduledItem? waiting))
            {
                waiting.Pause();
                _askingWord = Option.None<IVisualElementScheduledItem>();
            }
        }

        /// <summary>Does what the slip's plate says: asks for the table once more, or leaves the page there is no table for.</summary>
        private void PressSlip(SlipAct act)
        {
            switch (act)
            {
                case SlipAct.TryAgain:
                    Do(_navigator.AskForTheTableAgain);
                    break;
                case SlipAct.Back:
                    Do(_navigator.LeaveLeague);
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
