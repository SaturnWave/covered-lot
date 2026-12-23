using System.Collections;
using System.IO;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Client.CaptureRun;

namespace CoveredLot.Client
{
    /// <summary>
    /// The paper tickets' captures, a development run (DevRun.TicketCaptures, Q199): in each window of the forms' captures,
    /// the home with the ticket to the Daily Lot, new, not played and solved; the day's page in each of its states, for the
    /// player the picked design is drawn for (<see cref="DailySamples"/>); and a first try at the day's lot on the play
    /// screen, alone and under the slip that asks before it is left. Each is a PNG named after its window and its state, to
    /// be laid beside the design's picture (docs/design-q198). Each host plays from a save in a folder of its own. A release
    /// build never runs it.
    /// </summary>
    public static class TicketCaptureRun
    {
        public static IEnumerator Run(UIDocument document, string folder)
        {
            Directory.CreateDirectory(folder);
            PanelSettings panel = PanelOf(document);
            foreach (Window window in FormWindows)
            {
                RenderTexture before = panel.targetTexture;
                RenderTexture shown = window.NewTexture();
                panel.targetTexture = shown;
                if (before != null)
                {
                    before.Release();
                }

                yield return null;
                yield return null;
                yield return Tickets(document, new Shooter(shown, folder), folder, window);
            }

            Debug.Log("TicketCaptureRun: saved the paper tickets' captures in " + folder);
            Finished = true;
        }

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

        private static IEnumerator DaysPage(UIDocument document, Navigator navigator, Window window)
        {
            navigator.ShowDaily();
            yield return Settled(Host(document, navigator, window));
        }

        /// <summary>Waits until the screen has faded in and its paragraphs are broken into lines, which takes a few updates.</summary>
        private static IEnumerator Settled(ScreenHost host)
        {
            yield return Wait(0.4f);
            yield return Still(host);
        }

        /// <summary>The navigator of the design's player with the day standing so, over a save in a folder of the captures' own.</summary>
        private static Navigator PlayerWith(DailySample sample, string folder)
        {
            string own = Path.Combine(folder, "save");
            Directory.CreateDirectory(own);
            var saves = new FileTestSaves(own);
            saves.Write(DailySamples.Save);
            var texts = new ResourcesLevelTexts();
            return new Navigator(
                saves,
                form => LevelCatalogue.Load(texts, form),
                OwnerCode.Shipped,
                StoppedClock.Instance,
                NoAttemptLog.Instance,
                NoOfferBook.Instance,
                AnalystOnTheSpot.Instance,
                Option.Some(DailySamples.DeskOf(sample, texts)),
                Option.None<LeagueDesk>());
        }
    }
}
