using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's Daily Lot (Q182, drawn as Q199 picked): home's ticket opens the day's page (<see cref="ShowDaily"/>),
    /// whose plate plays the day's lot (<see cref="PlayDaily"/>), asking the server for it first when the phone does not have
    /// it; a try left or ended comes back to the page, and the page goes back home. The desk knows the tries and what came of
    /// them (<see cref="DailyDesk"/>); the navigator pays the gold the desk says was earned. A try at the Daily Lot is no
    /// attempt at a level: the attempts' log hears nothing of it.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The level whose win opens the Daily Lot to the player (Q124).</summary>
        private static readonly LevelNumber DailyOpensAt = new(20);

        /// <summary>The player's Daily Lot; None for a navigator made without one.</summary>
        private readonly Option<DailyDesk> _daily;

        /// <summary>
        /// What to do when the screen changed with no press of the player's: an answer of the server came, or a new day
        /// began while the game was away. The client repaints. Nothing by default.
        /// </summary>
        public Action ScreenUpdated { get; set; } = () => { };

        /// <summary>
        /// The player's Daily Lot once it is open to them: from level 20's win on (Q124), and for good once they know it, as
        /// the owner's switch between the forms takes the stars away. In the test build it is the owner's alone: what the
        /// testers were told of their play data does not cover the Daily Lot's record, which goes to the game's server.
        /// </summary>
        private Option<DailyDesk> OpenDaily =>
            IsOwner && _daily.TryGet(out DailyDesk? desk) && (desk.IsKnown || _stars.Of(DailyOpensAt).HasValue)
                ? _daily
                : Option.None<DailyDesk>();

        /// <summary>On the home screen, shows the Daily Lot's page of today. Elsewhere, or before it is open to the player, it changes nothing.</summary>
        public void ShowDaily()
        {
            if (Screen is AppScreen.Home && OpenDaily.TryGet(out DailyDesk? desk))
            {
                ShowDailyPage(desk, desk.Today);
            }
        }

        /// <summary>
        /// On the Daily Lot's page, plays the day's lot: the first try, from where it was left, or a practice once the first
        /// has ended. While the phone does not have the lot, the page asks the server for it
        /// (<see cref="DailyNotice.Asking"/>) and the try begins with the answer; the page says so when none comes, or there
        /// is no lot, and the same press asks again. While it asks, and on any other screen, it changes nothing.
        /// </summary>
        public void PlayDaily()
        {
            if (!(Screen is AppScreen.Daily daily) || daily.Notice == DailyNotice.Asking || !_daily.TryGet(out DailyDesk? desk))
            {
                return;
            }

            if (BeginsTheTry(desk, daily.Page.Day))
            {
                return;
            }

            var asking = new AppScreen.Daily(daily.Page, DailyNotice.Asking, daily.LeagueInShort);
            Show(asking, EndedBy.Quit);
            desk.AskForToday(ask => Answered(desk, asking, ask));
        }

        /// <summary>On the Daily Lot's page, puts away the notice that there is no connection, or no lot: today's page shows. Otherwise it changes nothing.</summary>
        public void CloseDailyNotice()
        {
            if (Screen is AppScreen.Daily { Notice: DailyNotice.NoConnection or DailyNotice.NoLot } && _daily.TryGet(out DailyDesk? desk))
            {
                ShowDailyPage(desk, desk.Today);
            }
        }

        /// <summary>
        /// Leaves the Daily Lot's page for the home screen, past what the league has to tell the player, if anything; an answer
        /// still on its way is kept by the desk. On any other screen it changes nothing.
        /// </summary>
        public void LeaveDaily()
        {
            if (Screen is AppScreen.Daily && !TellsOfTheLeague())
            {
                Show(HomeScreen(), EndedBy.Quit);
            }
        }

        /// <summary>
        /// What becomes of the try at the Daily Lot when the player leaves it now, which the play screen asks about first;
        /// None when it leaves at once: the try has ended, or it is a practice with no move made. None off the Daily Lot.
        /// </summary>
        public Option<LeavingTheTry> AsksBeforeLeaving
        {
            get
            {
                if (!(Screen is AppScreen.PlayingDaily playing) || !(playing.Play.Session.Outcome is Outcome.InPlay))
                {
                    return Option.None<LeavingTheTry>();
                }

                return playing.Play.Counts ? Option.Some(LeavingTheTry.StaysOpen)
                    : playing.Play.Session.MovesMade.Value > 0 ? Option.Some(LeavingTheTry.IsLost)
                    : Option.None<LeavingTheTry>();
            }
        }

        /// <summary>
        /// Leaves the try at the Daily Lot for its day's page: a first try in play stays open, to go on with, a practice is
        /// over, and one that has ended shows what came of it. On any other screen it changes nothing.
        /// </summary>
        public void LeaveTheTry()
        {
            if (Screen is AppScreen.PlayingDaily playing && _daily.TryGet(out DailyDesk? desk))
            {
                ShowDailyPage(desk, playing.Play.Lot.Day);
            }
        }

        /// <summary>
        /// Gives the first try at the Daily Lot up: it has ended, not solved, and its day's page says so. A practice, a try
        /// that has ended or any other screen has none to give up. Returns whether it was given up.
        /// </summary>
        public bool GiveUpTheTry()
        {
            if (!(Screen is AppScreen.PlayingDaily playing) || !_daily.TryGet(out DailyDesk? desk) || !desk.GiveUp())
            {
                return false;
            }

            ShowDailyPage(desk, playing.Play.Lot.Day);
            return true;
        }

        /// <summary>The game goes to the background, where it may be stopped: the first try in play is kept as it stands.</summary>
        public void GoesToTheBackground()
        {
            if (_daily.TryGet(out DailyDesk? desk))
            {
                desk.KeepTheTry();
            }
        }

        /// <summary>
        /// The game is in front again, or has just started: what waits for the server is sent, home's ticket and the Daily Lot's
        /// page turn over to today when a new day began meanwhile, and the league's page asks for its table again, as the
        /// others have played on.
        /// </summary>
        public void ComesToTheFront()
        {
            if (!OpenDaily.TryGet(out DailyDesk? desk))
            {
                return;
            }

            desk.SendWaiting();
            if (_league.TryGet(out LeagueDesk? league))
            {
                league.SendWaiting();
            }

            switch (Screen)
            {
                case AppScreen.Home { DailyTicket: var ticket } when ticket.TryGet(out DailyPage? page) && page.Day != desk.Today:
                    Show(HomeScreen(), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.Daily { Notice: DailyNotice.None } daily when daily.Page.Day != desk.Today:
                    ShowDailyPage(desk, desk.Today);
                    ScreenUpdated();
                    break;
                case AppScreen.League { IsChoosingSign: false } page when league is not null:
                    ShowLeaguePage(league, page.Page.Span.Kind, page.Back);
                    ScreenUpdated();
                    break;
            }
        }

        /// <summary>The desk's way to the player's gold, and to the screen when an answer changed what it shows.</summary>
        private void Follow(DailyDesk desk)
        {
            desk.Earned = EarnedAtTheDaily;
            desk.Changed = () => ShowWhatChanged(desk);
        }

        private AppScreen.Daily DailyScreen(DailyDesk desk, UtcDay day, DailyNotice notice) => new(desk.PageOf(day), notice, LeagueNow);

        private void ShowDailyPage(DailyDesk desk, UtcDay day)
        {
            Show(DailyScreen(desk, day, DailyNotice.None), EndedBy.Quit);
            desk.PageShown(day);
        }

        /// <summary>Plays the day's lot when the phone has it, the first try or a practice; returns whether it has.</summary>
        private bool BeginsTheTry(DailyDesk desk, UtcDay day)
        {
            if (!desk.Begin(day).TryGet(out DailyPlay? play))
            {
                return false;
            }

            Show(new AppScreen.PlayingDaily(play), EndedBy.Quit);
            return true;
        }

        /// <summary>
        /// The server's answer to the page that asked, while the player is still on it: the try begins, or the page says what
        /// came. Once they have left it, an answer with the lot only changes what the ticket and the page show.
        /// </summary>
        private void Answered(DailyDesk desk, AppScreen.Daily asking, DailyAsk ask)
        {
            if (!ReferenceEquals(Screen, asking))
            {
                if (ask is DailyAsk.Open or DailyAsk.Played)
                {
                    ShowWhatChanged(desk);
                }

                return;
            }

            switch (ask)
            {
                case DailyAsk.Open open:
                    // The desk has just kept the lot of that day, so its try begins.
                    _ = BeginsTheTry(desk, open.Day);
                    break;
                case DailyAsk.Played played:
                    ShowDailyPage(desk, played.Day);
                    break;
                case DailyAsk.NoLot:
                    Show(DailyScreen(desk, asking.Page.Day, DailyNotice.NoLot), EndedBy.Quit);
                    break;
                case DailyAsk.NoAnswer:
                    Show(DailyScreen(desk, asking.Page.Day, DailyNotice.NoConnection), EndedBy.Quit);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(ask), "The navigator has no step for this answer.");
            }

            ScreenUpdated();
        }

        /// <summary>
        /// An answer changed the day's figures or how the player stands: the page that shows the day, or home's ticket, is
        /// made anew. A page that is asking for the lot stays, as its own answer makes it anew (<see cref="Answered"/>).
        /// </summary>
        private void ShowWhatChanged(DailyDesk desk)
        {
            switch (Screen)
            {
                case AppScreen.Home:
                    Show(HomeScreen(), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.Daily { Notice: not DailyNotice.Asking } daily:
                    Show(DailyScreen(desk, daily.Page.Day, daily.Notice), EndedBy.Quit);
                    ScreenUpdated();
                    break;
            }
        }

        private void EarnedAtTheDaily(Gold earned)
        {
            _gold = new Gold(_gold.Value + earned.Value);
            KeepSave();
            _book.GoldChanged(GoldSource.Daily, earned, _gold);
        }
    }
}
