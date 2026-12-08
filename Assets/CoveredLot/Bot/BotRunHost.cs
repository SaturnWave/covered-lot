using System;
using System.Collections;
using System.Globalization;
using System.IO;
using CoveredLot.Client;
using PuzzleCore;
using UnityEngine;

namespace CoveredLot.Bot
{
    /// <summary>
    /// A development build's bot run (DevRun.Bot), launched with "-e covered-lot-run bot" and, to change the defaults,
    /// "-e covered-lot-bot seed=7,bot=greedy,legs=level-one": it plays the legs in a new folder of its own under the
    /// install's, "bot/run-001" and on, never in the install's save or play data, and writes the report there. The log then
    /// gives the report and the exit code, 0 when every check passed, 1 when one failed and 2 when the settings are no bot
    /// run's, and the app quits with that code.
    /// </summary>
    internal sealed class BotRunHost : MonoBehaviour
    {
        /// <summary>The folder under the install's that holds the bot runs' folders.</summary>
        public const string RunsFolderName = "bot";

        /// <summary>The most run folders the bot makes, "run-001" to "run-999", before it plays no more.</summary>
        private const int MostRuns = 999;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OfferTheBot() => BotLaunch.Starter = Option.Some<Action>(Begin);

        private static void Begin()
        {
            var host = new GameObject(nameof(BotRunHost));
            DontDestroyOnLoad(host);
            host.AddComponent<BotRunHost>();
        }

        private IEnumerator Start()
        {
            switch (BotRunSettings.Read(LaunchRequest.RequestedBotSettings().Or(string.Empty)))
            {
                case BotRunRequest.Invalid invalid:
                    Debug.LogError("Covered Lot bot run: " + invalid.Reason);
                    Quit(BotExit.UsageError);
                    yield break;
                case BotRunRequest.Valid valid:
                    yield return Play(valid.Settings);
                    yield break;
                default:
                    throw new InvalidOperationException("A bot run's settings are read in no other way.");
            }
        }

        private static IEnumerator Play(BotRunSettings settings)
        {
            if (!NewRunFolder(Path.Combine(Application.persistentDataPath, RunsFolderName)).TryGet(out string? folder))
            {
                Debug.LogError("Covered Lot bot run: the folder " + RunsFolderName + " holds " + MostRuns.ToString(CultureInfo.InvariantCulture) + " runs already, so nothing is played.");
                Quit(BotExit.UsageError);
                yield break;
            }

            BotReport report;
            using (var run = new GameBot(folder, settings))
            {
                yield return run.Play();
                report = run.Report;
            }

            if (report.Passed)
            {
                Debug.Log(report.Text());
            }
            else
            {
                Debug.LogError(report.Text());
            }

            Quit(report.Exit);
        }

        /// <summary>The first run folder not there yet, "run-001" to "run-999"; None once all are.</summary>
        private static Option<string> NewRunFolder(string runs)
        {
            for (int run = 1; run <= MostRuns; run++)
            {
                string folder = Path.Combine(runs, "run-" + run.ToString("000", CultureInfo.InvariantCulture));
                if (!Directory.Exists(folder))
                {
                    return Option.Some(folder);
                }
            }

            return Option.None<string>();
        }

        private static void Quit(BotExit exit)
        {
            int code = (int)exit;
            Debug.Log("Covered Lot bot run: exit " + code.ToString(CultureInfo.InvariantCulture));
            Application.Quit(code);
        }
    }
}
