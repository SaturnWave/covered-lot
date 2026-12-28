using System.Collections;
using System.IO;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Session;
using UnityEngine.UIElements;
using static CoveredLot.Client.CaptureRun;
using static CoveredLot.Client.MetaCaptureRun;
using static CoveredLot.Client.TicketCaptureRun;

namespace CoveredLot.Client
{
    /// <summary>
    /// The pictures of the game for its page in the store, a development run (DevRun.StoreCaptures, P15 item 10): each
    /// <see cref="StorePicture"/> of the player of <see cref="StoreSamples"/>, on the screens a release build makes
    /// (<see cref="ReleaseHost"/>), so none shows what only a test build has. They are taken for phones, for tablets and for
    /// the open screen of a folding phone, each named after its place on the page. A release build never makes the run.
    /// </summary>
    public static class StoreCaptureRun
    {
        /// <summary>
        /// The shapes Google Play takes, without a display's bars, as the game shows full screen: 9:16, 16:9, and the square it
        /// asks games for beside them from April 2027 on.
        /// </summary>
        private static readonly Window[] Shapes =
        {
            new("phone", 1080, 1920, top: 0, bottom: 0),
            new("tablet", 2560, 1440, top: 0, bottom: 0),
            new("fold", 2076, 2076, top: 0, bottom: 0),
        };

        private static readonly (StorePicture Picture, string Name)[] Pictures =
        {
            (StorePicture.CoveredLevel, "1-level"), (StorePicture.DailyLot, "2-daily"), (StorePicture.Duel, "3-duel"), (StorePicture.League, "4-league"),
            (StorePicture.Ground, "5-ground"), (StorePicture.Win, "6-win"), (StorePicture.Home, "7-home"), (StorePicture.Replay, "8-replay"),
        };

        public static IEnumerator Run(UIDocument document, string folder) =>
            InEachWindow(document, folder, Shapes, (shot, window) => All(document, shot, folder, window));

        private static IEnumerator All(UIDocument document, Shooter shot, string folder, Window window)
        {
            foreach ((StorePicture picture, string name) in Pictures)
            {
                Navigator navigator = PlayerOf(picture, folder);
                StoreSamples.Open(picture, navigator);
                ScreenHost host = ReleaseHost(document, navigator, window);
                yield return Settled(host);
                if (navigator.Screen.SessionInPlay.TryGet(out GameSession? session))
                {
                    yield return SlideOut(host, StoreSamples.SlidesOf(picture, session));
                }

                if (picture == StorePicture.Home)
                {
                    yield return AtRest(host.Home, StyleNames.PlayButton);
                }

                while (!host.Replay.IsIdle)
                {
                    yield return null;
                }

                yield return shot.Take(window.Name + "-" + name);
            }
        }

        /// <summary>The navigator of the picture's player at their home, over a save in a folder of the run's own, kept as a phone keeps the campaign's.</summary>
        private static Navigator PlayerOf(StorePicture picture, string folder)
        {
            string own = Path.Combine(folder, "save");
            Directory.CreateDirectory(own);
            CampaignSaves saves = StoreStart.SavesIn(own);
            saves.Write(StoreSamples.SaveOf(picture));

            return PlayerOver(saves, StoreSamples.DesksOf(picture, new ResourcesLevelTexts()));
        }
    }
}
