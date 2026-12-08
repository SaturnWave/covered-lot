using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;
using Motion = CoveredLot.Core.Settings.Motion;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The settings (P12 item 11), in a 360 x 800 panel with the game's theme, over a save the tests keep and read back. A
    /// launch over a save's settings applies them before any screen opens: the play screen sends a piece out as they say,
    /// and the level's and the home screen's demo clocks run at their speed and reduce motion as they say. The owner's level
    /// list opens the settings, which show the save's, a picked choice cream with a tick and the other dark, and Back
    /// returns to the list. A press changes its setting at once: the save keeps it (Q169), and the play screen and the
    /// clocks take it. Slower fades at the slowest speed and Faster at the fastest, and a press on a faded step or on the
    /// picked choice keeps nothing. Every plate and the speed lie whole inside the column, each as wide as its words need,
    /// in a release and in a development build. The play screen offers no way to the settings. Settings a script changes, as
    /// the bot does as a leg begins, take the same path: before a fresh install's code they reach the play screen and the
    /// clocks at once, and the first save keeps them.
    /// </summary>
    [HostileCulture]
    public sealed class SettingsViewTests : UITestFixture
    {
        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly TestPlayer Owner = new TestPlayer.Owner(TestForm.A);

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void A_launch_applies_the_save_s_settings_which_the_list_s_Settings_shows_and_Back_returns_to_the_list()
        {
            var kept = new PlaySettings(SlideBy.Tap, Speed(70), Motion.Reduced);
            ScreenHost host = Show(new MemorySaves(TestSave.Start(Owner).WithSettings(kept)), BuildKind.Release);
            SlideBy slideAtLaunch = host.Play.SlideBy;
            (float Speed, bool Reduced) sceneAtLaunch = (host.SceneClock.Speed, host.SceneClock.Reduced);
            (float Speed, bool Reduced) attractAtLaunch = (host.AttractClock.Speed, host.AttractClock.Reduced);

            ClickReading(simulate, host, ListOf(host), "SETTINGS");
            bool listCovered = !Shows(host, StyleNames.LevelList);
            List<string> heads = Texts(host.SettingsView, StyleNames.SettingHead);
            List<string> words = Texts(host.SettingsView, StyleNames.ButtonLabel);
            List<string> picked = Picked(host);
            List<string> ticked = Ticked(host);
            string speed = SpeedShown(host);
            Click(simulate, host, host.SettingsView, StyleNames.Press4);

            Assert.That(slideAtLaunch, Is.EqualTo(SlideBy.Tap), "how the play screen sends a piece out at the launch");
            Assert.That(sceneAtLaunch, Is.EqualTo((0.7f, true)), "the level's clock's speed and reduce motion at the launch");
            Assert.That(attractAtLaunch, Is.EqualTo((0.7f, true)), "the home screen's demo's clock's speed and reduce motion at the launch");
            Assert.That(listCovered, Is.True, "whether the settings covered the level list");
            Assert.That(heads, Is.EqualTo(new[] { "SLIDE BY", "MOTION SPEED", "REDUCE MOTION" }), "the settings' headings");
            Assert.That(words, Is.EqualTo(new[] { "DRAG", "TAP", "SLOWER", "FASTER", "OFF", "ON" }), "the plates' words");
            Assert.That(picked, Is.EqualTo(new[] { "TAP", "ON" }), "the choices shown picked: cream");
            Assert.That(ticked, Is.EqualTo(picked), "the choices with a tick");
            Assert.That(speed, Is.EqualTo("70%"), "the speed shown");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after Back");
            Assert.That(Shows(host, StyleNames.Settings), Is.False, "whether the settings show after Back");
        }

        [Test]
        public void Each_press_changes_its_setting_at_once_which_the_save_keeps_and_the_play_screen_and_the_clocks_take()
        {
            var saves = new MemorySaves(TestSave.Start(Owner));
            ScreenHost host = Show(saves, BuildKind.Release);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");
            int writtenBefore = saves.Written.Count;

            ClickReading(simulate, host, host.SettingsView, "TAP");
            SlideBy slideAfterTap = host.Play.SlideBy;
            ClickReading(simulate, host, host.SettingsView, "SLOWER");
            ClickReading(simulate, host, host.SettingsView, "SLOWER");
            string slowed = SpeedShown(host);
            ClickReading(simulate, host, host.SettingsView, "FASTER");
            ClickReading(simulate, host, host.SettingsView, "ON");
            var changed = new PlaySettings(SlideBy.Tap, Speed(95), Motion.Reduced);

            Assert.That(slideAfterTap, Is.EqualTo(SlideBy.Tap), "how the play screen sends a piece out after TAP");
            Assert.That(slowed, Is.EqualTo("90%"), "the speed after Slower twice");
            Assert.That(SpeedShown(host), Is.EqualTo("95%"), "the speed after Faster");
            Assert.That(Picked(host), Is.EqualTo(new[] { "TAP", "ON" }), "the choices shown picked");
            Assert.That(saves.Written.Count - writtenBefore, Is.EqualTo(5), "the saves written: one for each press");
            Assert.That(saves.Written[saves.Written.Count - 1].Settings, Is.EqualTo(changed), "the settings the save keeps");
            Assert.That((host.SceneClock.Speed, host.SceneClock.Reduced), Is.EqualTo((0.95f, true)), "the level's clock's speed and reduce motion");
            Assert.That((host.AttractClock.Speed, host.AttractClock.Reduced), Is.EqualTo((0.95f, true)), "the home screen's demo's clock's speed and reduce motion");
        }

        [TestCase(25, "SLOWER", "25%")]
        [TestCase(150, "FASTER", "150%")]
        public void At_an_end_of_the_speeds_its_step_is_faded_and_a_press_on_it_or_on_a_picked_choice_keeps_nothing(int percent, string step, string shown)
        {
            var saves = new MemorySaves(TestSave.Start(Owner).WithSettings(PlaySettings.Default.WithSpeed(Speed(percent))));
            ScreenHost host = Show(saves, BuildKind.Release);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");
            List<string> faded = Plates(host.SettingsView, StyleNames.SettingChoice)
                .Where(plate => plate.ClassListContains(StyleNames.Faded))
                .Select(WordsOf)
                .ToList();
            int writtenBefore = saves.Written.Count;

            ClickReading(simulate, host, host.SettingsView, step);
            ClickReading(simulate, host, host.SettingsView, "DRAG");
            ClickReading(simulate, host, host.SettingsView, "OFF");

            Assert.That(faded, Is.EqualTo(new[] { step }), "the steps shown faded");
            Assert.That(SpeedShown(host), Is.EqualTo(shown), "the speed shown after the press on the faded step");
            Assert.That(saves.Written.Count, Is.EqualTo(writtenBefore), "the saves written by the presses that change nothing");
        }

        [TestCase(BuildKind.Release)]
        [TestCase(BuildKind.Development)]
        public void Every_plate_and_the_speed_lie_whole_inside_the_column_a_row_apart_and_their_words_fit(BuildKind build)
        {
            ScreenHost host = Show(new MemorySaves(TestSave.Start(Owner)), build);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");

            VisualElement column = host.SettingsView.Q(className: StyleNames.Column) ?? throw new AssertionException("The settings have no column.");
            float left = column.worldBound.xMin + column.resolvedStyle.paddingLeft;
            float right = column.worldBound.xMax - column.resolvedStyle.paddingRight;
            List<VisualElement> rows = host.SettingsView.Query(className: StyleNames.SettingRow).ToList();
            Assert.That(rows.Count, Is.EqualTo(3), "the settings' rows");
            for (int index = 0; index < rows.Count; index++)
            {
                List<VisualElement> parts = rows[index].Children().ToList();
                Assert.That(parts.First().worldBound.xMin, Is.GreaterThanOrEqualTo(left - 0.5f), "where row " + index + " starts, against the column's content");
                Assert.That(parts.Last().worldBound.xMax, Is.LessThanOrEqualTo(right + 0.5f), "where row " + index + " ends, against the column's content");
                for (int part = 1; part < parts.Count; part++)
                {
                    Assert.That(parts[part - 1].worldBound.xMax, Is.LessThanOrEqualTo(parts[part].worldBound.xMin + 0.5f), "row " + index + "'s part " + part + ", against the one before it");
                }

                if (index > 0)
                {
                    Assert.That(rows[index - 1].worldBound.yMax, Is.LessThan(rows[index].worldBound.yMin), "row " + index + ", against the row above it");
                }
            }

            Assert.That(rows.Last().worldBound.yMax, Is.LessThanOrEqualTo(host.worldBound.yMax), "the last row's foot, against the panel's");
            Assert.That(SqueezedLabels(host.SettingsView), Is.Empty, "the words with less room than they need");
        }

        [Test]
        public void The_play_screen_offers_no_way_to_the_settings()
        {
            ScreenHost host = Show(new MemorySaves(TestSave.Start(Owner)), BuildKind.Release);

            Click(simulate, host, ListOf(host), StyleNames.LevelCell, 1);

            Assert.That(Shows(host, StyleNames.Play), Is.True, "whether a level is in play");
            Assert.That(Texts(host.Play, StyleNames.ButtonLabel), Has.None.EqualTo("SETTINGS"), "the play screen's plates");
        }

        [Test]
        public void Settings_a_script_changes_before_the_code_reach_the_play_screen_and_the_clocks_at_once_and_the_first_save()
        {
            var saves = new MemorySaves();
            ScreenHost host = Show(saves, BuildKind.Release);
            var changed = new PlaySettings(SlideBy.Tap, Speed(90), Motion.Reduced);

            host.ScriptChangeSettings(changed);
            SlideBy slide = host.Play.SlideBy;
            (float Speed, bool Reduced) scene = (host.SceneClock.Speed, host.SceneClock.Reduced);
            (float Speed, bool Reduced) attract = (host.AttractClock.Speed, host.AttractClock.Reduced);
            int writtenBeforeTheCode = saves.Written.Count;
            host.FirstLaunch.Code.value = "K7Q2MU";
            Click(simulate, host, host.FirstLaunch, StyleNames.PlayButton);

            Assert.That(slide, Is.EqualTo(SlideBy.Tap), "how the play screen sends a piece out once the settings changed");
            Assert.That(scene, Is.EqualTo((0.9f, true)), "the level's clock's speed and reduce motion once the settings changed");
            Assert.That(attract, Is.EqualTo((0.9f, true)), "the home screen's demo's clock's speed and reduce motion once the settings changed");
            Assert.That(writtenBeforeTheCode, Is.EqualTo(0), "the saves written before the code: a fresh install keeps none");
            Assert.That(saves.Written.Select(save => save.Settings), Is.EqualTo(new[] { changed }), "the settings of the saves written: the first save's");
        }

        private static MotionSpeed Speed(int percent) =>
            MotionSpeed.FromPercent(percent).TryGet(out MotionSpeed speed) ? speed : throw new AssertionException(percent + " is no motion speed.");

        private static VisualElement ListOf(ScreenHost host) =>
            host.Q(className: StyleNames.LevelList) ?? throw new AssertionException("The host has no level list.");

        private static string WordsOf(PlateButton plate) =>
            plate.Q<Label>(className: StyleNames.ButtonLabel)?.text ?? throw new AssertionException("A plate of the settings has no words.");

        /// <summary>The words of the choices shown picked: cream.</summary>
        private static List<string> Picked(ScreenHost host) =>
            Plates(host.SettingsView, StyleNames.SettingChoice).Where(plate => plate.ClassListContains(StyleNames.ToneOn)).Select(WordsOf).ToList();

        /// <summary>The words of the choices whose tick shows.</summary>
        private static List<string> Ticked(ScreenHost host) =>
            Plates(host.SettingsView, StyleNames.SettingChoice)
                .Where(plate => plate.Query<IconFigure>().ToList().Any(ShownElements.IsShown))
                .Select(WordsOf)
                .ToList();

        private static string SpeedShown(ScreenHost host)
        {
            List<string> speeds = Texts(host.SettingsView, StyleNames.SettingValue);
            Assert.That(speeds.Count, Is.EqualTo(1), "the speeds shown");
            return speeds[0];
        }

        private ScreenHost Show(MemorySaves saves, BuildKind build)
        {
            var navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, build);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }
    }
}
