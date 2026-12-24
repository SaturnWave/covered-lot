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
using PlayDataConsent = CoveredLot.Core.Data.PlayDataConsent;
using UtcInstant = SharedClient.UtcInstant;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The settings (P12 item 11), in a 360 x 800 panel with the game's theme, over a save the tests keep and read
    /// back. A launch over a save's settings applies them before any screen opens: the play screen sends a piece out as
    /// they say, and the level's and the home screen's demo clocks run at their speed and reduce motion as they say. The
    /// home screen's own two motions, the LOT plate's nudge and PLAY's pulse, stand still while motion is reduced.
    /// The owner's level list, which their home's LEVELS plate shows (Q179), and a tester's home open the settings,
    /// which show the save's, a picked choice cream with a tick and the other dark, and Back returns to the screen they
    /// were opened from. They are the place a tester's tag and Test data share (Q170): over a tester's settings the tag
    /// names the tester's code and form, and none shows over the owner's; with the play data, TEST DATA under the
    /// settings opens Test data, whose Back returns to the settings. Under all that lies what opens something else, which
    /// <see cref="SettingsFootTests"/> goes through. A press changes its setting at once: the save
    /// keeps it (Q169), and the play screen and the clocks take it. Slower fades at the slowest speed and Faster at the
    /// fastest, and a press on a faded step or on the picked choice keeps nothing. Every plate and the speed lie whole
    /// inside the column, each as wide as its words need, in a release and in a development build, a tester's tag over
    /// the settings and TEST DATA under them. On a display as short as the Fold's inner screen the settings scroll down
    /// to TEST DATA, which then takes a press, while Back stays in view. The play screen offers no way to the settings.
    /// Settings a script changes, as the bot does as a leg begins, take the same path: before a fresh install's code
    /// they reach the play screen and the clocks at once, and the first save keeps them.
    /// </summary>
    [HostileCulture]
    public sealed class SettingsViewTests : UITestFixture
    {
        private static readonly Vector2 PhonePanel = new(360, 800);

        /// <summary>A panel as short as the Fold's inner screen held sideways: as wide as a phone's, and about 373 units high.</summary>
        private static readonly Vector2 ShortPanel = new(360, 373);
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));
        private static readonly TestPlayer Owner = new TestPlayer.Owner(TestForm.A);

        /// <summary>The heading and the plates at the settings' foot, for a player with nothing online in a build whose privacy policy has no address.</summary>
        private const string FootHeading = "ABOUT";
        private static readonly string[] Foot = { "HELP", "CREDITS" };

        /// <summary>The headings of the settings every player has.</summary>
        private static readonly string[] Headings = { "SOUND", "MUSIC", "SLIDE BY", "MOTION SPEED", "REDUCE MOTION" };

        /// <summary>The words of their plates, row by row.</summary>
        private static readonly string[] Choices = { "OFF", "ON", "OFF", "ON", "DRAG", "TAP", "SLOWER", "FASTER", "OFF", "ON" };

        /// <summary>Form B's tester K7Q2MU, at Level 5.</summary>
        private static readonly TestSave TesterAtLevel5 = TestSave.Of(new TestPlayer.Tester(Parsed(TesterCode.Parse("K7Q2MU"))), new LevelNumber(5));

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void A_launch_applies_the_save_s_settings_which_the_list_s_Settings_shows_and_Back_returns_to_the_list()
        {
            var kept = new PlaySettings(SlideBy.Tap, Speed(70), Motion.Reduced, SoundSwitch.Off, MusicSwitch.On);
            ScreenHost host = Show(new MemorySaves(TestSave.Start(Owner).WithSettings(kept)), BuildKind.Release);
            SlideBy slideAtLaunch = host.Play.SlideBy;
            (float Speed, bool Reduced) sceneAtLaunch = (host.SceneClock.Speed, host.SceneClock.Reduced);
            (float Speed, bool Reduced) attractAtLaunch = (host.AttractClock.Speed, host.AttractClock.Reduced);

            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");
            bool listCovered = !Shows(host, StyleNames.LevelList);
            List<string> tag = Texts(host.SettingsView, StyleNames.TesterTag);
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
            Assert.That(tag, Is.Empty, "the tester's tag over the owner's settings");
            Assert.That(heads, Is.EqualTo(Headings.Append(FootHeading)), "the settings' headings");
            Assert.That(words, Is.EqualTo(Choices.Concat(Foot)), "the plates' words");
            Assert.That(picked, Is.EqualTo(new[] { "OFF", "ON", "TAP", "ON" }), "the choices shown picked: cream");
            Assert.That(ticked, Is.EqualTo(picked), "the choices with a tick");
            Assert.That(speed, Is.EqualTo("70%"), "the speed shown");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after Back");
            Assert.That(Shows(host, StyleNames.Settings), Is.False, "whether the settings show after Back");
        }

        [Test]
        public void SETTINGS_on_a_tester_s_home_opens_the_settings_under_the_tester_s_tag_and_Back_returns_home()
        {
            ScreenHost host = Show(new MemorySaves(TesterAtLevel5), BuildKind.Release);

            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            bool homeCovered = !Shows(host, StyleNames.Home);
            List<string> tag = Texts(host.SettingsView, StyleNames.TesterTag);
            VisualElement tagRow = host.SettingsView.Q(className: StyleNames.SettingsTag) ?? throw new AssertionException("The settings have no row for a tester's tag.");
            VisualElement firstHead = host.SettingsView.Q(className: StyleNames.SettingHead) ?? throw new AssertionException("The settings have no heading.");
            bool tagFirst = tagRow.worldBound.yMax <= firstHead.worldBound.yMin;
            List<string> heads = Texts(host.SettingsView, StyleNames.SettingHead);
            Click(simulate, host, host.SettingsView, StyleNames.Press4);

            Assert.That(homeCovered, Is.True, "whether the settings covered the home screen");
            Assert.That(tag, Is.EqualTo(new[] { "TESTER K7Q2MU", "FORM B" }), "the tester's tag over the settings");
            Assert.That(tagFirst, Is.True, "whether the tag's foot lies above the first heading");
            Assert.That(heads, Is.EqualTo(Headings.Append(FootHeading)), "the settings' headings");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows after Back");
            Assert.That(Shows(host, StyleNames.Settings), Is.False, "whether the settings show after Back");
        }

        [Test]
        public void With_the_play_data_TEST_DATA_under_the_settings_opens_Test_data_whose_Back_returns_to_the_settings()
        {
            ScreenHost host = Show(new MemorySaves(TestSave.Start(Owner)), BuildKind.Release, Option.Some<IPlayDataChoice>(new AnsweredChoice()));
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");
            List<string> words = Texts(host.SettingsView, StyleNames.ButtonLabel);
            List<VisualElement> rows = RowsSeen(host);
            PlateButton testData = PlateReading(host.SettingsView, "TEST DATA");
            bool underTheSettings = rows.Count == Headings.Length && rows.Last().worldBound.yMax < testData.worldBound.yMin;

            ClickReading(simulate, host, host.SettingsView, "TEST DATA");
            bool testDataShown = Shows(host, StyleNames.PlayData);
            bool settingsCovered = !Shows(host, StyleNames.Settings);
            Click(simulate, host, DataViewOf(host), StyleNames.Press4);
            bool settingsAfterTestData = Shows(host, StyleNames.Settings);
            Click(simulate, host, host.SettingsView, StyleNames.Press4);

            Assert.That(words, Is.EqualTo(Choices.Append("TEST DATA").Concat(Foot)), "the plates' words");
            Assert.That(underTheSettings, Is.True, "whether TEST DATA lies under the last of the settings' rows");
            Assert.That(testDataShown, Is.True, "whether Test data shows after TEST DATA");
            Assert.That(settingsCovered, Is.True, "whether Test data covered the settings");
            Assert.That(settingsAfterTestData, Is.True, "whether the settings show after Test data's Back");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after the settings' Back");
        }

        [Test]
        public void Each_press_changes_its_setting_at_once_which_the_save_keeps_and_the_play_screen_and_the_clocks_take()
        {
            var saves = new MemorySaves(TestSave.Start(Owner));
            ScreenHost host = Show(saves, BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");
            int writtenBefore = saves.Written.Count;

            ClickReading(simulate, host, host.SettingsView, "TAP");
            SlideBy slideAfterTap = host.Play.SlideBy;
            ClickReading(simulate, host, host.SettingsView, "SLOWER");
            ClickReading(simulate, host, host.SettingsView, "SLOWER");
            string slowed = SpeedShown(host);
            ClickReading(simulate, host, host.SettingsView, "FASTER");
            ClickReading(simulate, host, SettingRow(host, "REDUCE MOTION"), "ON");
            ClickReading(simulate, host, SettingRow(host, "SOUND"), "OFF");
            ClickReading(simulate, host, SettingRow(host, "MUSIC"), "OFF");
            var changed = new PlaySettings(SlideBy.Tap, Speed(95), Motion.Reduced, SoundSwitch.Off, MusicSwitch.Off);

            Assert.That(slideAfterTap, Is.EqualTo(SlideBy.Tap), "how the play screen sends a piece out after TAP");
            Assert.That(slowed, Is.EqualTo("90%"), "the speed after Slower twice");
            Assert.That(SpeedShown(host), Is.EqualTo("95%"), "the speed after Faster");
            Assert.That(Picked(host), Is.EqualTo(new[] { "OFF", "OFF", "TAP", "ON" }), "the choices shown picked");
            Assert.That(saves.Written.Count - writtenBefore, Is.EqualTo(7), "the saves written: one for each press");
            Assert.That(saves.Written[saves.Written.Count - 1].Settings, Is.EqualTo(changed), "the settings the save keeps");
            Assert.That((host.SceneClock.Speed, host.SceneClock.Reduced), Is.EqualTo((0.95f, true)), "the level's clock's speed and reduce motion");
            Assert.That((host.AttractClock.Speed, host.AttractClock.Reduced), Is.EqualTo((0.95f, true)), "the home screen's demo's clock's speed and reduce motion");
        }

        [TestCase(25, "SLOWER", "25%")]
        [TestCase(150, "FASTER", "150%")]
        public void At_an_end_of_the_speeds_its_step_is_faded_and_a_press_on_it_or_on_a_picked_choice_keeps_nothing(int percent, string step, string shown)
        {
            var saves = new MemorySaves(TestSave.Start(Owner).WithSettings(PlaySettings.Default.WithSpeed(Speed(percent)).WithMotion(Motion.Full)));
            ScreenHost host = Show(saves, BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");
            List<string> faded = Plates(host.SettingsView, StyleNames.SettingChoice)
                .Where(plate => plate.ClassListContains(StyleNames.Faded))
                .Select(WordsOf)
                .ToList();
            int writtenBefore = saves.Written.Count;

            ClickReading(simulate, host, host.SettingsView, step);
            ClickReading(simulate, host, host.SettingsView, "DRAG");
            ClickReading(simulate, host, SettingRow(host, "REDUCE MOTION"), "OFF");
            ClickReading(simulate, host, SettingRow(host, "SOUND"), "ON");
            ClickReading(simulate, host, SettingRow(host, "MUSIC"), "ON");

            Assert.That(faded, Is.EqualTo(new[] { step }), "the steps shown faded");
            Assert.That(SpeedShown(host), Is.EqualTo(shown), "the speed shown after the press on the faded step");
            Assert.That(saves.Written.Count, Is.EqualTo(writtenBefore), "the saves written by the presses that change nothing");
        }

        [TestCase(BuildKind.Release)]
        [TestCase(BuildKind.Development)]
        public void Every_plate_and_the_speed_lie_whole_inside_the_column_a_row_apart_and_their_words_fit(BuildKind build)
        {
            ScreenHost host = Show(new MemorySaves(TestSave.Start(Owner)), build);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");

            VisualElement column = host.SettingsView.Q(className: StyleNames.Column) ?? throw new AssertionException("The settings have no column.");
            float left = column.worldBound.xMin + column.resolvedStyle.paddingLeft;
            float right = column.worldBound.xMax - column.resolvedStyle.paddingRight;
            List<VisualElement> rows = RowsSeen(host);
            Assert.That(rows.Count, Is.EqualTo(Headings.Length), "the settings' rows");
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

        [TestCase(BuildKind.Release)]
        [TestCase(BuildKind.Development)]
        public void A_tester_s_tag_and_TEST_DATA_lie_whole_inside_the_column_over_and_under_the_settings_and_their_words_fit(BuildKind build)
        {
            ScreenHost host = Show(new MemorySaves(TesterAtLevel5), build, Option.Some<IPlayDataChoice>(new AnsweredChoice()));
            Click(simulate, host, host.Home, StyleNames.HomeSettings);

            VisualElement column = host.SettingsView.Q(className: StyleNames.Column) ?? throw new AssertionException("The settings have no column.");
            float left = column.worldBound.xMin + column.resolvedStyle.paddingLeft;
            float right = column.worldBound.xMax - column.resolvedStyle.paddingRight;
            VisualElement tag = host.SettingsView.Q(className: StyleNames.TesterTag) ?? throw new AssertionException("The settings have no tester's tag.");
            List<VisualElement> rows = RowsSeen(host);
            PlateButton testData = PlateReading(host.SettingsView, "TEST DATA");
            ScrollView scroll = host.SettingsView.Q<ScrollView>(className: StyleNames.SettingsScroll) ?? throw new AssertionException("The settings have no scroll.");

            Assert.That(rows.Count, Is.EqualTo(Headings.Length), "the settings' rows");
            Assert.That(tag.worldBound.xMin, Is.GreaterThanOrEqualTo(left - 0.5f), "where the tag starts, against the column's content");
            Assert.That(tag.worldBound.xMax, Is.LessThanOrEqualTo(right + 0.5f), "where the tag ends, against the column's content");
            Assert.That(tag.worldBound.yMax, Is.LessThan(rows[0].worldBound.yMin), "the tag's foot, against the first row's top");
            Assert.That(testData.worldBound.xMin, Is.GreaterThanOrEqualTo(left - 0.5f), "where TEST DATA starts, against the column's content");
            Assert.That(testData.worldBound.xMax, Is.LessThanOrEqualTo(right + 0.5f), "where TEST DATA ends, against the column's content");
            Assert.That(testData.worldBound.yMin, Is.GreaterThan(rows.Last().worldBound.yMax), "TEST DATA's top, against the last row's foot");
            Assert.That(testData.worldBound.yMax, Is.LessThanOrEqualTo(scroll.contentViewport.worldBound.yMax + 0.5f), "TEST DATA's foot, against the scroll's view: a phone's panel needs no scroll");
            Assert.That(SqueezedLabels(host.SettingsView), Is.Empty, "the words with less room than they need, the tag's included");
        }

        [TestCase(BuildKind.Release)]
        [TestCase(BuildKind.Development)]
        public void On_a_short_display_the_settings_scroll_to_TEST_DATA_which_then_takes_a_press_while_Back_stays_in_view(BuildKind build)
        {
            panelSize = ShortPanel;
            ScreenHost host = Show(new MemorySaves(TesterAtLevel5), build, Option.Some<IPlayDataChoice>(new AnsweredChoice()));
            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            ScrollView scroll = host.SettingsView.Q<ScrollView>(className: StyleNames.SettingsScroll) ?? throw new AssertionException("The settings have no scroll.");
            PlateButton testData = PlateReading(host.SettingsView, "TEST DATA");
            bool belowTheViewAtFirst = testData.worldBound.yMin > scroll.contentViewport.worldBound.yMax;

            scroll.ScrollTo(testData);
            Settle(simulate, host);
            Rect view = scroll.contentViewport.worldBound;
            PlateButton back = Plates(host.SettingsView, StyleNames.Press4)[0];
            VisualElement? picked = host.panel.Pick(testData.worldBound.center);
            bool reached = picked is not null && (picked == testData || testData.Contains(picked));
            Rect testDataScrolled = testData.worldBound;
            simulate.Click(testData);
            Settle(simulate, host);

            Assert.That(belowTheViewAtFirst, Is.True, "the premise: TEST DATA starts below the scroll's view");
            Assert.That(scroll.worldBound.yMax, Is.LessThanOrEqualTo(ShortPanel.y + 0.5f), "the foot of the scroll, against the panel's");
            Assert.That(back.worldBound.yMin, Is.GreaterThanOrEqualTo(-0.5f), "the top of Back, against the panel's");
            Assert.That(back.worldBound.yMax, Is.LessThanOrEqualTo(view.yMin + 0.5f), "the foot of Back, against the scroll's view: Back stays above it");
            Assert.That(testDataScrolled.yMin, Is.GreaterThanOrEqualTo(view.yMin - 0.5f), "TEST DATA's top once scrolled to, against the scroll's view");
            Assert.That(testDataScrolled.yMax, Is.LessThanOrEqualTo(view.yMax + 0.5f), "TEST DATA's foot once scrolled to, against the scroll's view");
            Assert.That(reached, Is.True, "whether a press at TEST DATA's centre reaches it");
            Assert.That(Shows(host, StyleNames.PlayData), Is.True, "whether Test data shows after the press");
        }

        [Test]
        public void On_a_phone_without_animations_REDUCE_MOTION_is_on_until_the_player_turns_it_off()
        {
            var saves = new MemorySaves(TestSave.Start(Owner));
            ScreenHost host = Show(saves, BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            ClickReading(simulate, host, ListOf(host), "SETTINGS");
            int writtenBefore = saves.Written.Count;

            host.FollowThePhone(Motion.Reduced);
            List<string> pickedForThePhone = Picked(host);
            (bool Scene, bool Attract) reducedForThePhone = (host.SceneClock.Reduced, host.AttractClock.Reduced);
            int writtenForThePhone = saves.Written.Count - writtenBefore;
            ClickReading(simulate, host, SettingRow(host, "REDUCE MOTION"), "OFF");
            host.FollowThePhone(Motion.Full);
            host.FollowThePhone(Motion.Reduced);

            Assert.That(pickedForThePhone, Is.EqualTo(new[] { "ON", "ON", "DRAG", "ON" }), "the choices shown picked before the player has chosen");
            Assert.That(reducedForThePhone, Is.EqualTo((true, true)), "whether the level's clock and the demo's reduced motion then");
            Assert.That(writtenForThePhone, Is.EqualTo(0), "the saves written for the phone's setting");
            Assert.That(Picked(host), Is.EqualTo(new[] { "ON", "ON", "DRAG", "OFF" }), "the choices shown picked once the player has chosen OFF, whatever the phone is set to");
            Assert.That((host.SceneClock.Reduced, host.AttractClock.Reduced), Is.EqualTo((false, false)), "whether the clocks reduce motion then");
            Assert.That(saves.Written.Last().Settings, Is.EqualTo(PlaySettings.Default.WithMotion(Motion.Full)), "the settings the save keeps");
        }

        [Test]
        public void With_reduced_motion_the_home_s_LOT_plate_and_PLAY_stand_still_until_motion_is_full_again()
        {
            ScreenHost host = Show(new MemorySaves(TesterAtLevel5), BuildKind.Release);
            PlaySettings full = host.Navigator.Settings;

            (bool Plate, bool Play) atFirst = MovesOnTheHome(host);
            host.ScriptChangeSettings(full.WithMotion(Motion.Reduced));
            host.Advance(20f);
            (bool Plate, bool Play) reduced = MovesOnTheHome(host);
            host.ScriptChangeSettings(full);
            (bool Plate, bool Play) again = MovesOnTheHome(host);

            Assert.That(atFirst, Is.EqualTo((true, true)), "whether the LOT plate and PLAY move at first");
            Assert.That(reduced, Is.EqualTo((false, false)), "whether they move with reduced motion");
            Assert.That(again, Is.EqualTo((true, true)), "whether they move once motion is full again");
        }

        [Test]
        public void The_play_screen_offers_no_way_to_the_settings()
        {
            ScreenHost host = Show(new MemorySaves(TestSave.Start(Owner)), BuildKind.Release);

            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            Click(simulate, host, ListOf(host), StyleNames.LevelCell, 1);

            Assert.That(Shows(host, StyleNames.Play), Is.True, "whether a level is in play");
            Assert.That(Texts(host.Play, StyleNames.ButtonLabel), Has.None.EqualTo("SETTINGS"), "the play screen's plates");
        }

        [Test]
        public void Settings_a_script_changes_before_the_code_reach_the_play_screen_and_the_clocks_at_once_and_the_first_save()
        {
            var saves = new MemorySaves();
            ScreenHost host = Show(saves, BuildKind.Release);
            var changed = new PlaySettings(SlideBy.Tap, Speed(90), Motion.Reduced, SoundSwitch.On, MusicSwitch.Off);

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

        /// <summary>Whether the LOT plate leaves its place, and whether PLAY grows, in 4 s of the home, in which the design has each move.</summary>
        private static (bool Plate, bool Play) MovesOnTheHome(ScreenHost host)
        {
            LotPlate lot = host.Home.Q<LotPlate>() ?? throw new AssertionException("The home has no LOT plate.");
            PlateButton play = Plates(host.Home, StyleNames.PlayButton)[0];
            bool plateMoves = false;
            bool playMoves = false;
            for (int step = 0; step < 80; step++)
            {
                host.Advance(50f);
                plateMoves |= !Mathf.Approximately(lot.style.translate.value.x.value, 0f);
                playMoves |= !Mathf.Approximately(play.style.scale.value.value.x, 1f);
            }

            return (plateMoves, playMoves);
        }

        private static MotionSpeed Speed(int percent) =>
            MotionSpeed.FromPercent(percent).TryGet(out MotionSpeed speed) ? speed : throw new AssertionException(percent + " is no motion speed.");

        private static VisualElement ListOf(ScreenHost host) =>
            host.Q(className: StyleNames.LevelList) ?? throw new AssertionException("The host has no level list.");

        private static string WordsOf(PlateButton plate) =>
            plate.Q<Label>(className: StyleNames.ButtonLabel)?.text ?? throw new AssertionException("A plate of the settings has no words.");

        /// <summary>The settings' rows the player sees, from the top, without the foot's; the league's is not one until they have been told of it (Q190).</summary>
        private static List<VisualElement> RowsSeen(ScreenHost host)
        {
            VisualElement foot = host.SettingsView.Q(className: StyleNames.SettingsFoot) ?? throw new AssertionException("The settings have no foot.");

            return host.SettingsView.Query(className: StyleNames.SettingRow).ToList().Where(row => ShownElements.IsShown(row) && !foot.Contains(row)).ToList();
        }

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

        [Test]
        public void The_closed_test_s_settings_show_no_tester_s_tag_and_a_privacy_policy_plate_that_opens_the_notice()
        {
            const string notice = "https://example.com/privacy";
            var opened = new List<string>();
            var navigator = new Navigator(new MemorySaves(TesterAtLevel5), form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, BuildKind.Release, TesterIdentity.Hidden, Option.Some(notice), opened.Add);
            rootVisualElement.Add(host);
            Settle(simulate, host);

            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            List<string> tag = Texts(host.SettingsView, StyleNames.TesterTag);
            List<string> words = Texts(host.SettingsView, StyleNames.ButtonLabel);
            ClickReading(simulate, host, host.SettingsView, "PRIVACY POLICY");

            Assert.That(tag, Is.Empty, "the tester's tag over the settings");
            Assert.That(words, Is.EqualTo(Choices.Append("PRIVACY POLICY").Concat(Foot)), "the plates' words");
            Assert.That(opened, Is.EqualTo(new[] { notice }), "the addresses opened");
            Assert.That(host.DataView.HasValue, Is.False, "whether the host has the play data's screens");
        }

        private static PlayDataView DataViewOf(ScreenHost host) =>
            host.DataView.TryGet(out PlayDataView? view) ? view : throw new AssertionException("The host has no play data's screens.");

        private static T Parsed<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new AssertionException("Did not parse.");

        /// <summary>The screens over the save, with no play data, where they start, every motion played out.</summary>
        private ScreenHost Show(MemorySaves saves, BuildKind build) => Show(saves, build, Option.None<IPlayDataChoice>());

        /// <summary>The screens over the save and the play data's consent, where they start, every motion played out.</summary>
        private ScreenHost Show(MemorySaves saves, BuildKind build, Option<IPlayDataChoice> playData)
        {
            var navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, build, playData);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }

        /// <summary>A player's kept answer to the play data's consent, playing without sending, so that no consent screen covers the screens.</summary>
        private sealed class AnsweredChoice : IPlayDataChoice
        {
            public Option<PlayDataConsent> Consent { get; } =
                Option.Some<PlayDataConsent>(new PlayDataConsent.NotSending(PlayDataConsent.CurrentNotice, new UtcInstant(1_796_000_000)));

            public void SendMyPlayData() => throw new AssertionException("The settings ask for no answer.");

            public void PlayWithoutSending() => throw new AssertionException("The settings ask for no answer.");

            public void StopAndDelete() => throw new AssertionException("The settings ask for no answer.");
        }
    }
}
