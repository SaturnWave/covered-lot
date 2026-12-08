using System.Collections;
using System.IO;
using System.Linq;
using CoveredLot.Bot;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using UnityEngine.TestTools;

namespace CoveredLot.Tests.PlayMode
{
    /// <summary>
    /// The game bot's level-one leg in the Main scene in Play mode, under the culture the run names, asked for with the
    /// settings line a development build's launch takes: the bot's virtual finger plays a tester's install through the Input
    /// System and the screens, as a player's touches reach them, until Planner3 wins Level 1. Each move is checked against
    /// the engine's plan and the lot, every step against the log, the presses and the save, and the win must be kept across
    /// a restart. The run's folder is the test's own, under the temporary folder: deleted after a pass, kept after a
    /// failure with the report and the picture of the stop, its path written to the test's output. The report is written
    /// to the test's output either way.
    /// </summary>
    [HostileCulture]
    public sealed class BotLevelOneTests
    {
        /// <summary>Ten minutes: a batch-mode editor's frames are slow, and the leg loads the scene twice and plays every move's motion.</summary>
        private const int LongestRunMs = 600_000;

        private string _folder = string.Empty;
        private GameBot? _run;

        [SetUp]
        public void NameTheRunsFolder() => _folder = Path.Combine(Path.GetTempPath(), "covered-lot-bot-" + System.Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TakeTheBotAway()
        {
            _run?.Dispose();
            _run = null;
            if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
            {
                TestContext.Out.WriteLine("The bot run's folder is kept: " + _folder);
                return;
            }

            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator Planner3_wins_level_one_through_the_screens_and_a_restart_keeps_the_win()
        {
            _run = new GameBot(_folder, SettingsOf("seed=1,bot=planner3,legs=level-one"));

            yield return _run.Play();

            TestContext.Out.WriteLine(_run.Report.Text());
            Assert.That(_run.Report.Passed, Is.True, _run.Report.Text());
            Assert.That(_run.Report.Legs.Single().Levels.Last().End, Is.EqualTo(LevelEnd.Won), _run.Report.Text());
        }

        private static BotRunSettings SettingsOf(string line) =>
            BotRunSettings.Read(line) switch
            {
                BotRunRequest.Valid valid => valid.Settings,
                BotRunRequest.Invalid invalid => throw new AssertionException("The test asks for a bot run wrongly: " + invalid.Reason),
                _ => throw new AssertionException("A settings line is read as valid or invalid."),
            };
    }
}
