using System.Collections;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;
using static CoveredLot.Client.CaptureRun;
using static CoveredLot.Client.TicketCaptureRun;

namespace CoveredLot.Client
{
    /// <summary>
    /// The captures of what stands around the levels, a development run (DevRun.MetaCaptures, Q229), in the windows of the paper
    /// tickets' (<see cref="TicketCaptureRun"/>): the home of a player whose lives count, and the card over it while a level
    /// waits for one, as each of <see cref="LivesSamples"/> has them. A release build never runs it.
    /// </summary>
    public static class MetaCaptureRun
    {
        private static readonly (LivesSample Sample, string Name)[] Homes =
        {
            (LivesSample.FourHeld, "home-lives"), (LivesSample.NoneHeld, "home-nolives"), (LivesSample.NoAdLeft, "home-noad"), (LivesSample.OneBack, "home-lifeback"),
        };

        public static IEnumerator Run(UIDocument document, string folder) =>
            InEachWindow(document, folder, (shot, window) => HomesWithLives(document, shot, folder, window));

        private static IEnumerator HomesWithLives(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((LivesSample sample, string name) in Homes)
            {
                Navigator navigator = PlayerWith(sample, folder);
                LivesSamples.Open(sample, navigator);
                ScreenHost host = Host(document, navigator, window);
                yield return Wait(0.9f);
                yield return AtRest(host.Home, StyleNames.PlayButton);
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        /// <summary>The navigator of the design's player with their lives standing so, at their home, the day's lot still to play and a duel's result new.</summary>
        private static Navigator PlayerWith(LivesSample lives, string folder)
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = DailySamples.DeskOf(DailySample.NotPlayed, texts);
            Desks desks = Desks.None.With(daily)
                .With(LeagueSamples.DeskBeside(DailySample.NotPlayed, daily))
                .With(DuelSamples.DeskOf(DuelSample.Page, texts))
                .With(ShopSamples.DeskOf(ShopSample.Page))
                .With(LivesSamples.DeskOf(lives));
            return PlayerOver(LivesSamples.Save, desks, folder);
        }
    }
}
