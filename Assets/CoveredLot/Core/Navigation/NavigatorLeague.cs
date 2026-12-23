using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's league (Q184 to Q190, drawn as Q199 picked), which stands on the Daily Lot: the plate on its page opens
    /// the league's (<see cref="ShowLeague()"/>), whose tabs turn between the week and the month (<see cref="ShowLeague(LeagueKind)"/>)
    /// and whose own row opens the choice of the player's sign. Two pages come by themselves once, when the player leaves the
    /// Daily Lot's page or presses the plate: how the league works, after their first counted try, where they say whether they
    /// are in; and what a period that has closed came to. The desk knows the tables and what waits to be shown
    /// (<see cref="LeagueDesk"/>).
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The player's league; None for a navigator made without one.</summary>
        private readonly Option<LeagueDesk> _league;

        /// <summary>The player's league, which is open to them with the Daily Lot.</summary>
        private Option<LeagueDesk> OpenLeague => OpenDaily.HasValue ? _league : Option.None<LeagueDesk>();

        /// <summary>
        /// The settings' switch for the league: whether the player is in. None while there is nothing to switch: the league is
        /// not open to them, or they have not been told how it works yet.
        /// </summary>
        public Option<LeagueSwitch> LeagueSetting =>
            !OpenLeague.TryGet(out LeagueDesk? desk) ? Option.None<LeagueSwitch>()
            : desk.Membership switch
            {
                LeagueMembership.NotAsked => Option.None<LeagueSwitch>(),
                LeagueMembership.In => Option.Some(LeagueSwitch.On),
                LeagueMembership.Leaving or LeagueMembership.Out => Option.Some(LeagueSwitch.Off),
                _ => throw new InvalidOperationException("The settings have no switch for this membership."),
            };

        /// <summary>Puts the settings' switch for the league so. While there is none it changes nothing.</summary>
        public void SwitchLeague(LeagueSwitch to)
        {
            if (!LeagueSetting.HasValue || !_league.TryGet(out LeagueDesk? desk))
            {
                return;
            }

            if (to == LeagueSwitch.On)
            {
                desk.Join();
            }
            else
            {
                desk.StayOut();
            }

            ShowWhatChanged(desk);
        }

        /// <summary>
        /// On the Daily Lot's page, opens the league: how it works for a player who has not been told, the result of a closed
        /// period that waits to be shown, or this week's page. For a player who stays out it changes nothing.
        /// </summary>
        public void ShowLeague()
        {
            if (Screen is AppScreen.Daily { Notice: DailyNotice.None or DailyNotice.Asking } && OpenLeague.TryGet(out LeagueDesk? desk))
            {
                switch (desk.Membership)
                {
                    case LeagueMembership.NotAsked:
                        Show(new AppScreen.LeagueIntro(LeagueWayBack.DailyPage), EndedBy.Quit);
                        break;
                    case LeagueMembership.In:
                        if (!ShowsAResult(desk, LeagueWayBack.DailyPage))
                        {
                            ShowLeaguePage(desk, LeagueKind.Weekly, LeagueWayBack.DailyPage);
                        }

                        break;
                }
            }
        }

        /// <summary>
        /// On the league's page, turns to the week's or the month's: to the result of the kind that waits to be shown, if one
        /// does, or to the present period. On the page of that kind, and on any other screen, it changes nothing.
        /// </summary>
        public void ShowLeague(LeagueKind kind)
        {
            if (Screen is AppScreen.League { IsChoosingSign: false } page && page.Page.Span.Kind != kind && _league.TryGet(out LeagueDesk? desk))
            {
                if (desk.ResultOf(kind).TryGet(out ClosedPeriod? result))
                {
                    Show(new AppScreen.LeagueClosed(result, page.Back), EndedBy.Quit);
                }
                else
                {
                    ShowLeaguePage(desk, kind, page.Back);
                }
            }
        }

        /// <summary>On the page that tells how the league works, the player says they are in: their week's page shows. Elsewhere it changes nothing.</summary>
        public void JoinLeague()
        {
            if (Screen is AppScreen.LeagueIntro intro && _league.TryGet(out LeagueDesk? desk))
            {
                desk.Join();
                ShowLeaguePage(desk, LeagueKind.Weekly, intro.Back);
            }
        }

        /// <summary>On that page, the player says they stay out: they go on to where they were heading. Elsewhere it changes nothing.</summary>
        public void StayOutOfLeague()
        {
            if (Screen is AppScreen.LeagueIntro intro && _league.TryGet(out LeagueDesk? desk))
            {
                desk.StayOut();
                GoBack(intro.Back);
            }
        }

        /// <summary>On a closed period's result, goes on to the present period's page. Elsewhere it changes nothing.</summary>
        public void ShowPresentPeriod()
        {
            if (Screen is AppScreen.LeagueClosed closed && _league.TryGet(out LeagueDesk? desk))
            {
                desk.ResultShown(closed.Closed);
                ShowLeaguePage(desk, closed.Closed.Span.Kind, closed.Back);
            }
        }

        /// <summary>On the league's page that had no answer, asks the server for the table once more. Elsewhere it changes nothing.</summary>
        public void AskForTheTableAgain()
        {
            if (Screen is AppScreen.League { Page: { Standing: LeagueStanding.NoAnswer } } page && _league.TryGet(out LeagueDesk? desk))
            {
                ShowLeaguePage(desk, page.Page.Span.Kind, page.Back);
            }
        }

        /// <summary>On the page of a period the player has not started, goes to the Daily Lot's page, whose lot starts it. Elsewhere it changes nothing.</summary>
        public void ShowDailyFromLeague()
        {
            if (Screen is AppScreen.League { Page: { Standing: LeagueStanding.NotStarted } })
            {
                GoBack(LeagueWayBack.DailyPage);
            }
        }

        /// <summary>
        /// The way back from the league's page, from a result, which counts as shown, and from how the league works, which is
        /// told another time, as nothing is answered: to where the player came from or was heading. While they choose their
        /// sign, back to the page, the sign as it was. On any other screen it changes nothing.
        /// </summary>
        public void LeaveLeague()
        {
            switch (Screen)
            {
                case AppScreen.League { IsChoosingSign: true } page:
                    Show(new AppScreen.League(page.Page, page.Back), EndedBy.Quit);
                    break;
                case AppScreen.League page:
                    GoBack(page.Back);
                    break;
                case AppScreen.LeagueIntro intro:
                    GoBack(intro.Back);
                    break;
                case AppScreen.LeagueClosed closed when _league.TryGet(out LeagueDesk? desk):
                    desk.ResultShown(closed.Closed);
                    GoBack(closed.Back);
                    break;
            }
        }

        /// <summary>On the league's page with a table, lets the player choose the sign beside their name. Elsewhere it changes nothing.</summary>
        public void ChooseSign()
        {
            if (Screen is AppScreen.League { IsChoosingSign: false, Page: { Standing: LeagueStanding.Ranked ranked } } page)
            {
                Show(new AppScreen.League(page.Page, page.Back, new SignChoice(ranked.You, ranked.You.Badge.Sign)), EndedBy.Quit);
            }
        }

        /// <summary>Picks a sign, or none, which nothing keeps yet (<see cref="KeepSign"/>). While the player is not choosing it changes nothing.</summary>
        public void PickSign(Option<PlayerSign> sign)
        {
            if (Screen is AppScreen.League page && page.Choice.TryGet(out SignChoice? choice) && choice.Picked != sign)
            {
                Show(new AppScreen.League(page.Page, page.Back, new SignChoice(choice.You, sign)), EndedBy.Quit);
            }
        }

        /// <summary>The player is done choosing: the sign picked stands beside their name, and the page shows it. While they are not choosing it changes nothing.</summary>
        public void KeepSign()
        {
            if (Screen is AppScreen.League page && page.Choice.TryGet(out SignChoice? choice) && _league.TryGet(out LeagueDesk? desk))
            {
                desk.ChooseSign(choice.Picked);
                Show(new AppScreen.League(desk.PageOf(page.Page.Span.Kind), page.Back), EndedBy.Quit);
            }
        }

        /// <summary>How the player stands in the league, as the Daily Lot's page and home's ticket tell it; None when nothing of it shows.</summary>
        private Option<LeagueInShort> LeagueNow => OpenLeague.TryGet(out LeagueDesk? desk) ? desk.InShort : Option.None<LeagueInShort>();

        /// <summary>
        /// Shows what the league has to tell a player who leaves the Daily Lot's page for home: how it works, once, or a closed
        /// period's result. Returns whether there was something.
        /// </summary>
        private bool TellsOfTheLeague()
        {
            if (!OpenLeague.TryGet(out LeagueDesk? desk))
            {
                return false;
            }

            if (desk.IsIntroDue)
            {
                Show(new AppScreen.LeagueIntro(LeagueWayBack.Home), EndedBy.Quit);
                return true;
            }

            return ShowsAResult(desk, LeagueWayBack.Home);
        }

        /// <summary>Shows the result of a closed period that waits to be shown, a week's before a month's; returns whether one did.</summary>
        private bool ShowsAResult(LeagueDesk desk, LeagueWayBack back)
        {
            if (!desk.ResultOf(LeagueKind.Weekly).TryGet(out ClosedPeriod? result) && !desk.ResultOf(LeagueKind.Monthly).TryGet(out result))
            {
                return false;
            }

            Show(new AppScreen.LeagueClosed(result, back), EndedBy.Quit);
            return true;
        }

        private void ShowLeaguePage(LeagueDesk desk, LeagueKind kind, LeagueWayBack back)
        {
            desk.PageShown(kind);
            Show(new AppScreen.League(desk.PageOf(kind), back), EndedBy.Quit);
        }

        private void GoBack(LeagueWayBack back)
        {
            if (back == LeagueWayBack.DailyPage && _daily.TryGet(out DailyDesk? desk))
            {
                ShowDailyPage(desk, desk.Today);
            }
            else
            {
                Show(HomeScreen(), EndedBy.Quit);
            }
        }

        private void Follow(LeagueDesk desk) => desk.Changed = () => Answered(desk);

        /// <summary>
        /// An answer of the server about the league came. A page that had no table yet makes way for a closed period's result
        /// that came with it; a page with a table stays, and the result waits until the player leaves.
        /// </summary>
        private void Answered(LeagueDesk desk)
        {
            if (Screen is AppScreen.League page && !(page.Page.Standing is LeagueStanding.Ranked)
                && desk.ResultOf(page.Page.Span.Kind).TryGet(out ClosedPeriod? result))
            {
                Show(new AppScreen.LeagueClosed(result, page.Back), EndedBy.Quit);
                ScreenUpdated();
                return;
            }

            ShowWhatChanged(desk);
        }

        /// <summary>
        /// How the player stands in the league has changed: the league's page, the Daily Lot's plate or home's ticket is made
        /// anew. While the player chooses their sign the page under the choice stays, as being done makes it anew.
        /// </summary>
        private void ShowWhatChanged(LeagueDesk desk)
        {
            switch (Screen)
            {
                case AppScreen.Home { DailyTicket: var ticket } when ticket.HasValue:
                    Show(HomeScreen(), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.Daily { Notice: not DailyNotice.Asking } daily:
                    Show(new AppScreen.Daily(daily.Page, daily.Notice, LeagueNow), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.League { IsChoosingSign: false } page:
                    Show(new AppScreen.League(desk.PageOf(page.Page.Span.Kind), page.Back), EndedBy.Quit);
                    ScreenUpdated();
                    break;
            }
        }
    }
}
