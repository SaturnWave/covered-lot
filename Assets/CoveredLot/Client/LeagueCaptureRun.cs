using System.Collections;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using static CoveredLot.Client.CaptureRun;
using static CoveredLot.Client.TicketCaptureRun;

namespace CoveredLot.Client
{
    /// <summary>
    /// The league's captures, a development run (DevRun.LeagueCaptures, Q199), in the windows of the paper tickets'
    /// (<see cref="TicketCaptureRun"/>), which hold the league's plate and the home's place too: each of
    /// <see cref="LeagueSamples"/>, the two tables scrolled to their end, a slip over the page and the league's switch in
    /// the settings. A release build never runs it.
    /// </summary>
    public static class LeagueCaptureRun
    {
        public static IEnumerator Run(UIDocument document, string folder) =>
            InEachWindow(document, folder, (shot, window) => League(document, shot, folder, window));

        private static IEnumerator League(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((LeagueSample sample, string name) in new[]
            {
                (LeagueSample.Week, "league"), (LeagueSample.Month, "league-month"), (LeagueSample.Intro, "league-intro"), (LeagueSample.Closed, "league-closed"),
                (LeagueSample.ClosedFirst, "league-closed1"), (LeagueSample.Waiting, "league-waiting"), (LeagueSample.Sign, "league-sign"),
                (LeagueSample.Asking, "league-asking"), (LeagueSample.Offline, "league-offline"),
            })
            {
                Navigator navigator = PlayerWith(sample, folder);
                LeagueSamples.Open(sample, navigator);
                ScreenHost host = Host(document, navigator, window);
                yield return Settled(host);
                yield return shot.Take(window.Name + "-" + name);
                if (sample is LeagueSample.Week or LeagueSample.Month)
                {
                    ScrollToTheEnd(host.League.Q<ScrollView>());
                    yield return Settled(host);
                    yield return shot.Take(window.Name + "-" + name + "-end");
                }
            }

            ScreenHost home = Host(document, PlayerWith(LeagueSample.Week, folder), window);
            yield return Settled(home);
            PressAll(home.Home, StyleNames.HomeSettings, 0);
            yield return Settled(home);
            ScrollToTheEnd(home.SettingsView.Q<ScrollView>());
            yield return Settled(home);
            yield return shot.Take(window.Name + "-settings-league");
        }

        /// <summary>The navigator of the design's player with their league standing so, at their home.</summary>
        private static Navigator PlayerWith(LeagueSample sample, string folder)
        {
            DailyDesk daily = LeagueSamples.DailyOf(sample, new ResourcesLevelTexts());
            return PlayerOver(daily, LeagueSamples.DeskOf(sample, daily), Option.None<DuelDesk>(), folder);
        }

        internal static void ScrollToTheEnd(ScrollView scroll) => scroll.scrollOffset = new Vector2(0f, scroll.verticalScroller.highValue);
    }
}
