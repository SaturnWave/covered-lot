using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Shop;
using PuzzleCore;
using PuzzleCore.Rules;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// What the navigator's Daily Lot, league and duels, which the game's server counts, have in common: a try the player leaves
    /// or gives up, the game going to the background and coming back, and a screen that changes with an answer of the server.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>
        /// What to do when the screen changed with no press of the player's: an answer of the server came, or a new day
        /// began while the game was away. The client repaints. Nothing by default.
        /// </summary>
        public Action ScreenUpdated { get; set; } = () => { };

        /// <summary>
        /// Whether the play screen shows a try at the Daily Lot or in a duel rather than a level: nothing helps the player in it,
        /// leaving it asks first, and what came of it is said on a page of its own.
        /// </summary>
        public bool PlaysATry => Screen is AppScreen.PlayingDaily or AppScreen.PlayingDuel;

        /// <summary>
        /// What becomes of the try at the Daily Lot, or in a duel, when the player leaves it now, which the play screen asks
        /// about first; None when it leaves at once: the try has ended, or it is a later one with no move made. None in a level
        /// and off the play screen.
        /// </summary>
        public Option<LeavingTheTry> AsksBeforeLeaving => Screen switch
        {
            AppScreen.PlayingDaily { Play: { Counts: true, Session: { Outcome: Outcome.InPlay } } } => Option.Some(LeavingTheTry.StaysOpen),
            AppScreen.PlayingDaily { Play: { Session: { Outcome: Outcome.InPlay, MovesMade: { Value: > 0 } } } } => Option.Some(LeavingTheTry.IsLost),
            AppScreen.PlayingDuel { Game: { Session: { Outcome: Outcome.InPlay } } } => Option.Some(LeavingTheTry.DuelStaysOpen),
            _ => Option.None<LeavingTheTry>(),
        };

        /// <summary>
        /// Leaves the try. One at the Daily Lot leads to its day's page: a first try in play stays open, to go on with, a
        /// later one is over, and one that has ended shows what came of it. One in a duel leads to the duels' page while it is in
        /// play, where it stays open, and else to what came of the duel. On any other screen it changes nothing.
        /// </summary>
        public void LeaveTheTry()
        {
            switch (Screen)
            {
                case AppScreen.PlayingDaily daily when _daily.TryGet(out DailyDesk? desk):
                    ShowDailyPage(desk, daily.Play.Lot.Day);
                    break;
                case AppScreen.PlayingDuel duel when _duels.TryGet(out DuelDesk? desk):
                    if (duel.Game.Session.Outcome is Outcome.InPlay && !duel.Game.Session.Conceded)
                    {
                        ShowDuelsPage(desk);
                    }
                    else
                    {
                        ShowWhatCame(desk, duel.Game.Lot.Duel);
                    }

                    break;
            }
        }

        /// <summary>
        /// Gives up the first try at the Daily Lot, or the one in a duel: it has ended, not solved, and its page says so. A
        /// later try, one that has ended or any other screen has none to give up. Returns whether it was given up.
        /// </summary>
        public bool GiveUpTheTry()
        {
            switch (Screen)
            {
                case AppScreen.PlayingDaily daily when _daily.TryGet(out DailyDesk? desk) && desk.GiveUp():
                    ShowDailyPage(desk, daily.Play.Lot.Day);
                    return true;
                case AppScreen.PlayingDuel duel when _duels.TryGet(out DuelDesk? desk) && desk.GiveUp():
                    ShowWhatCame(desk, duel.Game.Lot.Duel);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The lot in play lies still, as the Client tells in each such frame: a try that counts is kept once a move was made, for
        /// a crash gives no notice. A file takes its time on a phone, which nothing that moves is to wait for.
        /// </summary>
        public void LotLiesStill()
        {
            switch (Screen)
            {
                case AppScreen.PlayingDaily when _daily.TryGet(out DailyDesk? daily):
                    daily.KeepTheMoves();
                    break;
                case AppScreen.PlayingDuel when _duels.TryGet(out DuelDesk? duels):
                    duels.KeepTheMoves();
                    break;
            }
        }

        /// <summary>The game goes to the background, where it may be stopped: a try in play that counts is kept as it stands, and the copy of the player's progress is sent.</summary>
        public void GoesToTheBackground()
        {
            if (_daily.TryGet(out DailyDesk? daily))
            {
                daily.KeepTheTry();
            }

            if (_duels.TryGet(out DuelDesk? duels))
            {
                duels.KeepTheTry();
            }

            LeavesTheProgress();
        }

        /// <summary>
        /// The game is in front again, or has just started: it looks whether the player's account is still there, what waits for the
        /// server is sent, home's ticket and the Daily Lot's page turn over to today when a new day began meanwhile, the league's
        /// page and the duels' ask for the server's tables again, as the others have played on, the phone's store is asked for the
        /// player's purchases, and the copy of their progress is brought up to date. No step of theirs asked for any of it
        /// (<see cref="Unasked"/>).
        /// </summary>
        public void ComesToTheFront()
        {
            ComesToTheAccount();
            if (OpenDaily.TryGet(out DailyDesk? daily))
            {
                ComesToTheDaily(daily);
            }

            if (OpenDuels.TryGet(out DuelDesk? duels))
            {
                ComesToTheDuels(duels);
            }

            if (OpenShop.TryGet(out ShopDesk? shop))
            {
                shop.LookAtTheStore();
            }

            ComesToTheProgress();
            LookAheadForAds();
        }

        private void ComesToTheDaily(DailyDesk desk)
        {
            Unasked(() =>
            {
                desk.SendWaiting();
                if (_league.TryGet(out LeagueDesk? waiting))
                {
                    waiting.SendWaiting();
                }
            });

            switch (Screen)
            {
                case AppScreen.Home { DailyTicket: var ticket } when ticket.TryGet(out DailyPage? page) && page.Day != desk.Today:
                    Show(HomeScreen(), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.Daily { Notice: DailyNotice.None } shown when shown.Page.Day != desk.Today:
                    ShowDailyPage(desk, desk.Today);
                    ScreenUpdated();
                    break;
                case AppScreen.League { IsChoosingSign: false } page when _league.TryGet(out LeagueDesk? league):
                    Unasked(() => ShowLeaguePage(league, page.Page.Span.Kind, page.Back));
                    ScreenUpdated();
                    break;
            }
        }

        private void ComesToTheDuels(DuelDesk desk)
        {
            if (Screen is AppScreen.Duels { Notice: DuelNotice.None })
            {
                Unasked(() => ShowDuelsPage(desk));
                ScreenUpdated();
            }
            else
            {
                Unasked(desk.ComesBy);
            }
        }
    }
}
