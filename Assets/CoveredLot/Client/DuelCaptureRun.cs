using System.Collections;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;
using static CoveredLot.Client.CaptureRun;
using static CoveredLot.Client.LeagueCaptureRun;
using static CoveredLot.Client.TicketCaptureRun;

namespace CoveredLot.Client
{
    /// <summary>
    /// The duels' captures, a development run (DevRun.DuelCaptures, Q199), in the windows of the paper tickets'
    /// (<see cref="TicketCaptureRun"/>): the home with its two tickets, new, not played and played; each of
    /// <see cref="DuelSamples"/>, the two long lists scrolled to their end too; and a duel's try on the play screen, alone
    /// and under the slip that asks before it is left. A release build never runs it.
    /// </summary>
    public static class DuelCaptureRun
    {
        /// <summary>How long a page that waits for the server takes to say so, and a little more, in seconds.</summary>
        private const float UntilThePageSaysItAsks = 1f;

        private static readonly (DuelSample Sample, string Name)[] Pages =
        {
            (DuelSample.Page, "duel"), (DuelSample.FirstVisit, "duel-first"), (DuelSample.TryOpen, "duel-open"), (DuelSample.TryNotSent, "duel-unsent"),
            (DuelSample.Full, "duel-full"), (DuelSample.NoLot, "duel-nolot"), (DuelSample.Offline, "duel-none"),
            (DuelSample.FriendStart, "friend-start"), (DuelSample.CodeToSend, "friend"), (DuelSample.Typing, "friend-enter"), (DuelSample.CodeRefused, "friend-refused"),
            (DuelSample.Sending, "result-sending"), (DuelSample.NotSent, "result-unsent"), (DuelSample.Waiting, "result-waiting"),
            (DuelSample.WaitingNotSolved, "result-waiting-unsolved"), (DuelSample.FriendPlays, "result-friend-plays"),
            (DuelSample.Won, "result"), (DuelSample.FirstWin, "result-first"), (DuelSample.Lost, "result-lost"), (DuelSample.Drawn, "result-drawn"),
            (DuelSample.NeitherSolved, "result-unsolved"), (DuelSample.FriendWon, "result-friend"), (DuelSample.RivalNotSent, "result-noshow"),
            (DuelSample.NoRival, "result-void"), (DuelSample.CalledOff, "result-withdrawn"), (DuelSample.OpponentLeft, "result-left"), (DuelSample.Blocking, "result-block"),
            (DuelSample.ChoosingALine, "result-lines"), (DuelSample.LinesSaid, "result-said"), (DuelSample.LinesOff, "result-off"),
            (DuelSample.Watching, "replay"), (DuelSample.ReplayOffline, "replay-none"), (DuelSample.ReplayGone, "replay-gone"),
            (DuelSample.Board, "board"), (DuelSample.BoardTop, "board-top"), (DuelSample.BoardFarDown, "board-far"), (DuelSample.BoardSettling, "board-settling"),
            (DuelSample.BoardInactive, "board-inactive"), (DuelSample.BoardEmpty, "board-empty"), (DuelSample.BoardOffline, "board-none"),
        };

        public static IEnumerator Run(UIDocument document, string folder) =>
            InEachWindow(document, folder, (shot, window) => Duels(document, shot, folder, window));

        private static IEnumerator Duels(UIDocument document, Shooter shot, string folder, Window window)
        {
            yield return Homes(document, shot, folder, window);
            foreach ((DuelSample sample, string name) in Pages)
            {
                Navigator navigator = PlayerWith(DailySample.Solved, sample, folder);
                DuelSamples.Open(sample, navigator);
                ScreenHost host = Host(document, navigator, window);
                yield return AtRestOn(host, sample);
                yield return shot.Take(window.Name + "-" + name);
                if (sample is DuelSample.Page or DuelSample.BoardFarDown)
                {
                    ScrollToTheEnd(sample == DuelSample.Page ? host.Duels.Q<ScrollView>() : host.RatingBoard.List.Q<ScrollView>());
                    yield return Settled(host);
                    yield return shot.Take(window.Name + "-" + name + "-end");
                }
            }

            yield return Try(document, shot, folder, window);
        }

        /// <summary>The home in the design's three states: before the player knows either page, with a new result, and once both have been seen.</summary>
        private static IEnumerator Homes(UIDocument document, Shooter shot, string folder, Window window)
        {
            Navigator seen = PlayerWith(DailySample.Solved, DuelSample.Page, folder);
            seen.ShowDuels();
            seen.LeaveDuels();
            foreach ((Navigator navigator, string name) in new[]
            {
                (PlayerWith(DailySample.FirstDay, DuelSample.FirstVisit, folder), "home-fresh"),
                (PlayerWith(DailySample.NotPlayed, DuelSample.Page, folder), "home"),
                (seen, "home-played"),
            })
            {
                ScreenHost home = Host(document, navigator, window);
                yield return Wait(0.9f);
                yield return AtRest(home.Home, StyleNames.PlayButton);
                yield return shot.Take(window.Name + "-" + name);
            }
        }

        private static IEnumerator Try(UIDocument document, Shooter shot, string folder, Window window)
        {
            Navigator trying = PlayerWith(DailySample.Solved, DuelSample.TryOpen, folder);
            trying.ShowDuels();
            trying.StartDuel();
            ScreenHost play = Host(document, trying, window);
            yield return Wait(1.2f);
            yield return Settled(play);
            yield return shot.Take(window.Name + "-play-duel");
            PressAll(play.Play.Q(className: StyleNames.TopBar), StyleNames.Press4, 0);
            yield return Settled(play);
            yield return shot.Take(window.Name + "-play-duel-leave");
        }

        /// <summary>Waits until the page has faded in and says all it will; a replay, until the lot it is about stands still as well.</summary>
        private static IEnumerator AtRestOn(ScreenHost host, DuelSample sample)
        {
            yield return Settled(host);
            if (sample == DuelSample.Sending)
            {
                yield return Wait(UntilThePageSaysItAsks);
            }

            while (!host.Replay.IsIdle)
            {
                yield return null;
            }
        }

        /// <summary>The navigator of the design's player with the day and their duels standing so, and their league beside them, at their home.</summary>
        private static Navigator PlayerWith(DailySample day, DuelSample duels, string folder)
        {
            var texts = new ResourcesLevelTexts();
            DailyDesk daily = DailySamples.DeskOf(day, texts);
            return PlayerOver(Desks.None.With(daily).With(LeagueSamples.DeskBeside(day, daily)).With(DuelSamples.DeskOf(duels, texts)), folder);
        }
    }
}
