using System;
using CoveredLot.Client;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// Runs the design's captures in the editor (Covered Lot v2, docs/design-v2/compare): started with
    /// `-covered-lot-run captures` on its command line, the editor opens the Main scene and enters Play mode, where the
    /// game makes the captures run (DevRun.Captures); once it has saved its last capture, the editor leaves Play mode and
    /// quits. `-covered-lot-run ticket-captures` makes the paper tickets' captures the same way (DevRun.TicketCaptures),
    /// `league-captures` the league's (DevRun.LeagueCaptures), `duel-captures` the duels' (DevRun.DuelCaptures),
    /// `shop-captures` the shop's (DevRun.ShopCaptures), `meta-captures` the lives', Insight's and the stats'
    /// (DevRun.MetaCaptures) and `store-captures` the pictures for the store's page (DevRun.StoreCaptures). Run it without
    /// -nographics, so the panel renders:
    /// `Unity.exe -batchmode -projectPath . -covered-lot-run captures -logFile captures.log`.
    /// </summary>
    [InitializeOnLoad]
    internal static class CaptureLauncher
    {
        private const string MainScene = "Assets/CoveredLot/Scenes/Main.unity";

        static CaptureLauncher()
        {
            if (!CaptureRun.RequestedOn(Environment.GetCommandLineArgs()))
            {
                return;
            }

            EditorApplication.update += Watch;
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += () =>
                {
                    EditorSceneManager.OpenScene(MainScene);
                    EditorApplication.EnterPlaymode();
                };
            }
        }

        private static void Watch()
        {
            if (EditorApplication.isPlaying && CaptureRun.Finished)
            {
                EditorApplication.ExitPlaymode();
            }
            else if (!EditorApplication.isPlayingOrWillChangePlaymode && CaptureRun.Finished)
            {
                EditorApplication.Exit(0);
            }
        }
    }
}
