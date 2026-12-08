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
    /// run's, and the app quits with that code. The phone's screen stays on while the run plays. An exception the log takes
    /// ends the run where it is, as a failed one: Unity stops a coroutine that throws without disposing it, which would
    /// leave the phone's real touch off and the app open. Whatever throws as the run ends, the app quits.
    /// </summary>
    internal sealed class BotRunHost : MonoBehaviour
    {
        /// <summary>The folder under the install's that holds the bot runs' folders.</summary>
        public const string RunsFolderName = "bot";

        /// <summary>The most run folders the bot makes, "run-001" to "run-999", before it plays no more.</summary>
        private const int MostRuns = 999;

        /// <summary>The run in play; None before it begins and once it has ended.</summary>
        private Option<GameBot> _run = Option.None<GameBot>();

        /// <summary>The first exception the log took while the run played, with its stack; None while it took none.</summary>
        private Option<string> _thrown = Option.None<string>();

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
            Application.logMessageReceived += HearAThrow;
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

        /// <summary>
        /// Ends the run on the exception the log took, after stopping the run's coroutine where it was. The app quits even
        /// when the run cannot record the exception or write its report; an exception before the run was made quits it at
        /// once, as a failed run.
        /// </summary>
        private void Update()
        {
            if (!_thrown.TryGet(out string? thrown))
            {
                return;
            }

            StopAllCoroutines();
            enabled = false;
            if (!_run.TryGet(out GameBot? run))
            {
                Application.logMessageReceived -= HearAThrow;
                Quit(BotExit.CheckFailed);
                return;
            }

            try
            {
                run.EndOnAThrow(thrown);
            }
            finally
            {
                End(run);
            }
        }

        /// <summary>
        /// Keeps the phone's screen on while the run plays, as nobody touches it: the game lets the screen sleep off a level,
        /// so the setting is put back after the game's own change, in the same frame.
        /// </summary>
        private void LateUpdate()
        {
            if (_run.HasValue && Screen.sleepTimeout != SleepTimeout.NeverSleep)
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
        }

        private IEnumerator Play(BotRunSettings settings)
        {
            if (!NewRunFolder(Path.Combine(Application.persistentDataPath, RunsFolderName)).TryGet(out string? folder))
            {
                Debug.LogError("Covered Lot bot run: the folder " + RunsFolderName + " holds " + MostRuns.ToString(CultureInfo.InvariantCulture) + " runs already, so nothing is played.");
                Quit(BotExit.UsageError);
                yield break;
            }

            var run = new GameBot(folder, settings);
            _run = Option.Some(run);
            yield return run.Play();
            End(run);
        }

        /// <summary>Keeps the first exception the log takes from the host's start on, for Update to end the run on.</summary>
        private void HearAThrow(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception && !_thrown.HasValue)
            {
                _thrown = Option.Some(condition + "\n" + stackTrace);
            }
        }

        /// <summary>
        /// Gives the game its devices, its save folder and its screen's sleep back, logs the report, and quits with the run's
        /// code; when any of that throws, the app quits all the same, as a failed run.
        /// </summary>
        private void End(GameBot run)
        {
            Application.logMessageReceived -= HearAThrow;
            _run = Option.None<GameBot>();
            BotExit exit = BotExit.CheckFailed;
            try
            {
                run.Dispose();
                Screen.sleepTimeout = SleepTimeout.SystemSetting;
                LogTheReport(run.Report);
                exit = run.Report.Exit;
            }
            finally
            {
                Quit(exit);
            }
        }

        private static void LogTheReport(BotReport report)
        {
            if (report.Passed)
            {
                Debug.Log(report.Text());
            }
            else
            {
                Debug.LogError(report.Text());
            }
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
