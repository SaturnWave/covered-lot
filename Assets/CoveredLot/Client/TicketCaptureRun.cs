using System.Collections;
using System.IO;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Client.CaptureRun;

namespace CoveredLot.Client
{
    /// <summary>
    /// The paper tickets' captures, a development run (DevRun.TicketCaptures, Q199): in each window of the forms' captures,
    /// the home with the ticket to the Daily Lot alone, new, not played and solved; the day's page in each of its states, for
    /// the player the picked design is drawn for (<see cref="DailySamples"/>), and the picture SHARE sends of a day solved;
    /// and a first try at the day's lot on the play screen, alone and under the slip that asks before it is left. Each is a
    /// PNG named after its window and its state, to be laid beside the design's picture (docs/design-q198). Each host plays
    /// from a save in a folder of its own. A release build never runs it.
    /// </summary>
    public static class TicketCaptureRun
    {
        /// <summary>What the file of a shared picture is called after its window's name.</summary>
        internal const string SharedPictureName = "-daily-share.png";

        public static IEnumerator Run(UIDocument document, string folder) =>
            InEachWindow(document, folder, (shot, window) => Tickets(document, shot, folder, window));

        private static IEnumerator Tickets(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((DailySample sample, string name) in new[] { (DailySample.FirstDay, "home-new"), (DailySample.NotPlayed, "home"), (DailySample.Solved, "home-played") })
            {
                ScreenHost home = Host(document, PlayerWith(sample, folder), window);
                yield return Wait(0.9f);
                yield return AtRest(home.Home, StyleNames.PlayButton);
                yield return shot.Take(window.Name + "-" + name);
            }

            foreach ((DailySample sample, string name) in new[]
            {
                (DailySample.FirstDay, "daily-first"), (DailySample.NotPlayed, "daily"), (DailySample.TryOpen, "daily-open"), (DailySample.Solved, "daily-won"),
                (DailySample.NotSolved, "daily-failed"), (DailySample.SolvedLater, "daily-later"),
            })
            {
                yield return DaysPage(document, PlayerWith(sample, folder), window);
                yield return shot.Take(window.Name + "-" + name);
            }

            yield return SharedPicture(document, folder, window);

            Navigator offline = PlayerWith(DailySample.Offline, folder);
            offline.ShowDaily();
            offline.PlayDaily();
            yield return Settled(Host(document, offline, window));
            yield return shot.Take(window.Name + "-daily-none");

            Navigator trying = PlayerWith(DailySample.TryOpen, folder);
            trying.ShowDaily();
            trying.PlayDaily();
            ScreenHost play = Host(document, trying, window);
            yield return Wait(1.2f);
            yield return Settled(play);
            yield return shot.Take(window.Name + "-play-daily");
            PressAll(play.Play.Q(className: StyleNames.TopBar), StyleNames.Press4, 0);
            yield return Settled(play);
            yield return shot.Take(window.Name + "-play-leave");
        }

        /// <summary>
        /// Presses SHARE on the page of a day the first try solved, and keeps the picture it sends, printed as the game prints
        /// it: 1080 x 1350 pixels from every window.
        /// </summary>
        internal static IEnumerator SharedPicture(UIDocument document, string folder, Window window)
        {
            Navigator won = PlayerWith(DailySample.Solved, folder);
            won.ShowDaily();
            var phone = new GameOnlySharing();
            ScreenHost host = Host(document, ScreenHost.ForCaptures(won, phone, Option.None<TestStore>()), window);
            yield return Settled(host);
            PressAll(host.Daily, StyleNames.DailyShare, 0);
            if (phone.SharedCard.TryGet(out SharedDayCard? card))
            {
                string file = Path.Combine(folder, window.Name + SharedPictureName);
                new CardPrinter(document).Print(card, picture => File.WriteAllBytes(file, picture));
            }

            yield return Wait(0.5f);
        }

        private static IEnumerator DaysPage(UIDocument document, Navigator navigator, Window window)
        {
            navigator.ShowDaily();
            yield return Settled(Host(document, navigator, window));
        }

        /// <summary>Waits until the screen has faded in and its paragraphs are broken into lines, which takes a few updates.</summary>
        internal static IEnumerator Settled(ScreenHost host)
        {
            yield return Wait(0.4f);
            yield return Still(host);
        }

        /// <summary>The navigator of the design's player with the day standing so, and their league beside it.</summary>
        private static Navigator PlayerWith(DailySample sample, string folder)
        {
            DailyDesk daily = DailySamples.DeskOf(sample, new ResourcesLevelTexts());
            return PlayerOver(daily, LeagueSamples.DeskBeside(sample, daily), Option.None<DuelDesk>(), folder);
        }

        /// <summary>The navigator of the design's player over these, and over a save in a folder of the captures' own.</summary>
        /// <param name="duels">None for a player who has no duels.</param>
        internal static Navigator PlayerOver(DailyDesk daily, LeagueDesk league, Option<DuelDesk> duels, string folder) =>
            PlayerOver(DailySamples.Save, daily, league, duels, Option.None<ShopDesk>(), folder);

        /// <summary>The navigator of the player with this save over these.</summary>
        /// <param name="duels">None for a player who has no duels.</param>
        /// <param name="shop">None for a player who has no shop.</param>
        internal static Navigator PlayerOver(
            TestSave save, DailyDesk daily, LeagueDesk league, Option<DuelDesk> duels, Option<ShopDesk> shop, string folder)
        {
            string own = Path.Combine(folder, "save");
            Directory.CreateDirectory(own);
            var saves = new FileTestSaves(own);
            saves.Write(save);
            var texts = new ResourcesLevelTexts();
            return new Navigator(
                saves,
                form => LevelCatalogue.Load(texts, form),
                OwnerCode.Shipped,
                StoppedClock.Instance,
                NoAttemptLog.Instance,
                NoOfferBook.Instance,
                AnalystOnTheSpot.Instance,
                Option.Some(daily),
                Option.Some(league),
                duels,
                shop);
        }
    }
}
