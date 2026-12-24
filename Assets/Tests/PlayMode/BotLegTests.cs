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
    /// The game bot's legs in the Main scene in Play mode, under the culture the run names, each asked for with the settings
    /// line a development build's launch takes: the bot's virtual finger plays the game through the Input System and the
    /// screens, as a player's touches reach them. Each move is checked against the moves planned and the lot, every step
    /// against the log, the presses and the save, and each leg's own checks follow its screens. The run's folder is the
    /// test's own, under the temporary folder: deleted after a pass, kept after a failure with the report and the picture of
    /// the stop, its path written to the test's output. The report is written to the test's output either way. Each leg
    /// must have timed the frames of every fail, and of a level's open for every level it played; only the survey's and
    /// the long run's players send play data (Q4); and a run must give the editor its own UI focus hook back. The long run
    /// plays each form, and its report names the tester of the form the line asks for. The folders of those two legs, with
    /// their outboxes, the long run's once for each form, are kept in the project's artifacts/local/bot, where
    /// tools/validate-records.sh reads their play data.
    /// </summary>
    [HostileCulture]
    public sealed class BotLegTests
    {
        /// <summary>Ten minutes: a batch-mode editor's frames are slow, and a leg loads the scene again and plays every move's motion.</summary>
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
        public IEnumerator A_fresh_install_takes_the_testers_code_and_the_play_datas_answer_asks_nothing_at_a_fail_and_wins_levels_one_to_three() => Passes("seed=1,legs=first-launch");

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator Planner3_wins_level_one_through_the_screens_and_a_restart_keeps_the_win()
        {
            yield return Passes("seed=1,bot=planner3,legs=level-one");

            Assert.That(_run!.Report.Legs.Single().Levels.Last().End, Is.EqualTo(LevelEnd.Won), _run.Report.Text());
        }

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator The_onboardings_fails_give_two_free_spares_and_their_cards_lead_back_retry_and_give_up() => Passes("seed=1,legs=fails");

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator The_survey_asks_a_sending_tester_after_each_choice_tells_each_answer_and_skip_tells_nothing()
        {
            yield return Passes("seed=1,legs=survey");

            KeepTheLegsFolder(BotLeg.Survey, "survey");
        }

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator A_level_given_up_opens_the_next_and_a_fail_left_by_home_keeps_its_level() => Passes("seed=1,legs=concede");

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator The_fail_screen_sells_the_spare_and_the_rewind_for_gold_and_for_the_ad_within_its_caps() => Passes("seed=1,legs=offers");

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator The_owners_wins_with_two_three_and_two_stars_keep_three() => Passes("seed=1,legs=stars");

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator The_owners_settings_show_at_once_the_save_keeps_them_and_a_launch_applies_them() => Passes("seed=1,legs=settings");

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator The_owner_plays_down_to_no_lives_and_goes_on_by_the_ad_and_by_the_time_with_insight_taught_on_the_way() => Passes("seed=1,legs=lives");

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator In_tap_mode_planner3_wins_level_one_with_taps() => Passes("seed=1,legs=level-one,slide=tap");

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator A_sending_tester_of_form_b_wins_from_level_88_to_the_forms_last_and_home_and_the_save_keep_every_level_played()
        {
            yield return Passes("seed=1,legs=long-run,from=88");

            Assert.That(PlayerOfTheOnlyLeg(), Is.EqualTo("tester K7Q2MU on form B, sends play data (kept in the leg's folder)"), "The long run's player, as the report names them");
            KeepTheLegsFolder(BotLeg.LongRun, "long-run");
        }

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator A_sending_tester_of_form_a_wins_from_level_88_to_the_forms_last_and_home_and_the_save_keep_every_level_played()
        {
            yield return Passes("seed=1,legs=long-run,from=88,form=a");

            Assert.That(PlayerOfTheOnlyLeg(), Is.EqualTo("tester 23456B on form A, sends play data (kept in the leg's folder)"), "The long run's player, as the report names them");
            KeepTheLegsFolder(BotLeg.LongRun, "long-run-form-a");
        }

        /// <summary>
        /// Plays the run the line asks for and gives the game back; every check of every leg must pass, and the editor's
        /// UI focus hook must be its own again.
        /// </summary>
        private IEnumerator Passes(string line)
        {
#if UNITY_EDITOR
            object? editorsHook = UiFocusGate.HookValue();
#endif
            _run = new GameBot(_folder, SettingsOf(line));

            yield return _run.Play();
            _run.Dispose();

            TestContext.Out.WriteLine(_run.Report.Text());
            Assert.That(_run.Report.Passed, Is.True, _run.Report.Text());
#if UNITY_EDITOR
            Assert.That(UiFocusGate.HookValue(), Is.SameAs(editorsHook), "The run gives the editor its own UI focus hook back.");
#endif
            foreach (LegRecord leg in _run.Report.Legs)
            {
                Assert.That(leg.Frames.Count(frames => frames.Moment == FrameMoment.Fail), Is.EqualTo(leg.Levels.Count(level => level.End == LevelEnd.Failed)), "Every fail's frames are timed.");
                Assert.That(leg.Frames.Count(frames => frames.Moment == FrameMoment.LevelOpen), Is.GreaterThanOrEqualTo(leg.Levels.Count), "Every level played was timed as it opened.");
                Assert.That(leg.Player.Sends, Is.EqualTo(leg.Leg == BotLeg.Survey || leg.Leg == BotLeg.LongRun), "Only the survey's and the long run's players send play data.");
            }
        }

        /// <summary>The player of the run's only leg, as the report names them.</summary>
        private string PlayerOfTheOnlyLeg() =>
            _run is GameBot run ? run.Report.Legs.Single().Player.Text() : throw new AssertionException("The test played no run.");

        /// <summary>
        /// Copies the leg's folder to artifacts/local/bot/&lt;keptAs&gt; in the project, in place of what an earlier run left
        /// there, and writes where to the test's output.
        /// </summary>
        private void KeepTheLegsFolder(BotLeg leg, string keptAs)
        {
            string name = BotLegs.NameOf(leg);
            string kept = Path.Combine(Directory.GetCurrentDirectory(), "artifacts", "local", "bot", keptAs);
            if (Directory.Exists(kept))
            {
                Directory.Delete(kept, recursive: true);
            }

            CopyFolder(Path.Combine(_folder, name), kept);
            TestContext.Out.WriteLine("The " + name + " leg's folder is kept for tools/validate-records.sh: " + kept);
        }

        private static void CopyFolder(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string file in Directory.GetFiles(from))
            {
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
            }

            foreach (string folder in Directory.GetDirectories(from))
            {
                CopyFolder(folder, Path.Combine(to, Path.GetFileName(folder)));
            }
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
