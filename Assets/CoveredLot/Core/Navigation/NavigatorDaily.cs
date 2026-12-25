using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's Daily Lot (Q182, drawn as Q199 picked): home's ticket opens the day's page (<see cref="ShowDaily"/>),
    /// whose plate plays the day's lot (<see cref="PlayDaily"/>), asking the server for it first when the phone does not have
    /// it; a try left or ended comes back to the page, and the page goes back home. The desk knows the tries and what came of
    /// them (<see cref="DailyDesk"/>); the navigator pays the gold the desk says was earned. A ground that the days solved have
    /// just given is shown on a card before the page (<see cref="AppScreen.DailyPrize"/>). A try at the Daily Lot is no attempt
    /// at a level: the attempts' log hears nothing of it.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The level whose win opens the Daily Lot to the player (Q124).</summary>
        private static readonly LevelNumber DailyOpensAt = new(20);

        /// <summary>The player's Daily Lot; None for a navigator made without one.</summary>
        private readonly Option<DailyDesk> _daily;

        /// <summary>
        /// The player's Daily Lot once it is open to them: from level 20's win on (Q124), and for good once they know it, as
        /// the owner's switch between the packs takes the stars away and an update may move the numbers. A tester has none
        /// (<see cref="HasMoreThanLevels"/>).
        /// </summary>
        private Option<DailyDesk> OpenDaily =>
            HasMoreThanLevels && _daily.TryGet(out DailyDesk? desk) && (desk.IsKnown || IsPastLevel20) ? _daily : Option.None<DailyDesk>();

        /// <summary>
        /// Whether the player is past level 20, whose win opens what the onboarding keeps back (Q124). One who plays in order is
        /// while their next level is a later one, whatever stars the level with that number has: an update may have put another
        /// there (Q120).
        /// </summary>
        private bool IsPastLevel20 => PlaysInOrder ? _next.Value > DailyOpensAt.Value : _stars.Of(DailyOpensAt).HasValue;

        /// <summary>How the settings' switch for the streak stands (Q103); None until the player knows the Daily Lot, whose page alone shows it.</summary>
        public Option<StreakSwitch> StreakSetting =>
            OpenDaily.TryGet(out DailyDesk? desk) && desk.IsKnown ? Option.Some(desk.Streak) : Option.None<StreakSwitch>();

        /// <summary>Turns the settings' switch for the streak; while there is none, it changes nothing.</summary>
        public void SwitchStreak(StreakSwitch to)
        {
            if (StreakSetting.HasValue && OpenDaily.TryGet(out DailyDesk? desk))
            {
                desk.SwitchStreak(to);
            }
        }

        /// <summary>
        /// On the home screen, and on the shop's page of a ground that the days solved give, shows the Daily Lot's page of
        /// today. Elsewhere, or before it is open to the player, it changes nothing.
        /// </summary>
        public void ShowDaily()
        {
            if (!OpenDaily.TryGet(out DailyDesk? desk))
            {
                return;
            }

            switch (Screen)
            {
                case AppScreen.Home:
                    ShowDailyPage(desk, desk.Today);
                    break;
                case AppScreen.GroundInShop look:
                    if (_shop.TryGet(out ShopDesk? shop))
                    {
                        // The player leaves the shop from here, past its page.
                        shop.Seen(look.Page);
                    }

                    ShowDailyPage(desk, desk.Today);
                    break;
            }
        }

        /// <summary>On the card of a ground the player has just earned, their lots have it from now on, and the day's page follows. Elsewhere it changes nothing.</summary>
        public void UsePrize()
        {
            if (Screen is AppScreen.DailyPrize prize && _shop.TryGet(out ShopDesk? shop))
            {
                shop.Use(prize.Reward.Ground);
                LeavePrize();
            }
        }

        /// <summary>On that card, the player's lots stay as they are, and the day's page follows; the ground waits in the shop. Elsewhere it changes nothing.</summary>
        public void LeavePrize()
        {
            if (Screen is AppScreen.DailyPrize prize && _shop.TryGet(out ShopDesk? shop) && _daily.TryGet(out DailyDesk? desk))
            {
                shop.PrizeShown();
                ShowDailyPage(desk, prize.Day);
            }
        }

        /// <summary>
        /// On the Daily Lot's page, plays the day's lot: the first try, from where it was left, or a later one once the first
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

        /// <summary>The desk's way to the player's gold and Insight charges, and to the screen when an answer changed what it shows.</summary>
        private void Follow(DailyDesk desk)
        {
            desk.Earned = EarnedAtTheDaily;
            desk.DaySolved = SolvedADaily;
            desk.Changed = () => ShowWhatChanged(desk);
        }

        private AppScreen.Daily DailyScreen(DailyDesk desk, UtcDay day, DailyNotice notice) => new(desk.PageOf(day), notice, LeagueNow);

        /// <summary>
        /// Shows the day's page, past the card of a ground that the days solved have given and the player has not been shown. It may
        /// ask the server for what is new, but makes no account for the player: that is for <see cref="PlayDaily"/> (Q114).
        /// </summary>
        private void ShowDailyPage(DailyDesk desk, UtcDay day)
        {
            if (OpenShop.TryGet(out ShopDesk? shop) && shop.Prize.TryGet(out DailyReward? prize))
            {
                Show(new AppScreen.DailyPrize(day, prize, shop.SkinInUse), EndedBy.Quit);
                return;
            }

            Show(DailyScreen(desk, day, DailyNotice.None), EndedBy.Quit);
            Unasked(() => desk.PageShown(day));
        }

        /// <summary>Plays the day's lot when the phone has it, the first try or a later one; returns whether it has.</summary>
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
