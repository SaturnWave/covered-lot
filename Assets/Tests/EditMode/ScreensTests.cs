using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;
using PlayDataConsent = CoveredLot.Core.Data.PlayDataConsent;
using StarRating = CoveredLot.Core.Session.StarRating;
using UtcInstant = SharedClient.UtcInstant;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The screens around the play screen in the user's design (Covered Lot v2), driven as a player drives them in a panel of
    /// the UI Test Framework that no window shows (360 x 800 units, the design's phone; one test's is 360 x 373, as short as
    /// the Fold's inner screen held sideways), with the game's own theme, under the culture the run names. The owner's flow
    /// starts where a navigator over form A's shipped catalogue starts: on the level list, built from the design's parts;
    /// the owner's save opens their home screen, whose LEVELS plate shows that list and whose way back shows the home again
    /// (Q179); the problem screen shows for a catalogue that did not load. A tester's flow starts from a save in memory: the home
    /// screen at the save's next level, its bar's SETTINGS and Rules (Q170), PLAY, and the cards a tester gets (no Play
    /// again, Home for Levels). Home over a
    /// level the player can still give up shows the leave card first (P12 item 6), whose own Home or Levels leaves the
    /// level as it stands. Every motion plays out before a test reads the screen. The counts are asserted, so no check
    /// passes on an empty list.
    /// </summary>
    [HostileCulture]
    public sealed class ScreensTests : UITestFixture
    {
        /// <summary>The levels engine-sync.txt records for each form, listed after the Example; a sync that changes the count changes this.</summary>
        private const int ListedLevelCount = 91;

        /// <summary>The Example's piece that bumps into piece 4 at the start.</summary>
        private const int ExampleBumper = 5;

        /// <summary>What every culture plate's label starts with: "CULTURE: DEVICE", "CULTURE: TR-TR".</summary>
        private const string CulturePlateStart = "CULTURE: ";

        private static readonly Vector2 PhonePanel = new(360, 800);

        /// <summary>A panel as short as the Fold's inner screen held sideways: as wide as a phone's, and about 373 units high.</summary>
        private static readonly Vector2 ShortPanel = new(360, 373);

        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>
        /// A losing order of Level 1 (the warm-up's first, the same in both forms; five bays): the blue 0, the reds 5 and 6,
        /// the yellow 8, then the yellow 3, which the two before it have freed, fill the five bays with no three of a colour.
        /// </summary>
        private static readonly int[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        /// <summary>
        /// A phone's panel at the fixture's one pixel a unit. The fixture keeps its panel from test to test, density and all,
        /// so a test that sets its own density keeps it to itself.
        /// </summary>
        [SetUp]
        public void UseAPhonesPanel()
        {
            panelSize = PhonePanel;
            pixelsPerPoint = 1f;
        }

        /// <summary>
        /// The owner's list shows each of its switches whole on the phone (P12's phone check), each plate as wide as its words
        /// need: a development build's, which its culture plate makes too wide for one line, wrap, SETTINGS going under FORM
        /// and CULTURE, while a release build's, with no culture plate, keep one line. With the play data, TEST DATA is not
        /// among them: it is on the settings screen (Q170).
        /// </summary>
        [TestCase(BuildKind.Development, new[] { "FORM: A", "CULTURE: DEVICE", "SETTINGS" }, 2)]
        [TestCase(BuildKind.Release, new[] { "FORM: A", "SETTINGS" }, 1)]
        public void The_owner_s_list_shows_each_of_its_switches_whole(BuildKind build, string[] switches, int lines)
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            var navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, build, Option.Some<IPlayDataChoice>(new AnsweredChoice()));
            rootVisualElement.Add(host);
            Settle(simulate, host);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);

            VisualElement row = host.Q(className: StyleNames.LevelList).Query(className: StyleNames.ListBar).AtIndex(1);
            List<VisualElement> shown = row.Children().Where(ShownElements.IsShown).ToList();
            Assert.That(row.ClassListContains(StyleNames.ListBarWraps), Is.EqualTo(build == BuildKind.Development), "whether the switches' row wraps");
            Assert.That(Texts(row, StyleNames.ButtonLabel), Is.EqualTo(switches), "the switches shown");
            Assert.That(shown.Select(plate => plate.worldBound.yMin).Distinct().Count(), Is.EqualTo(lines), "the lines the switches take");
            Assert.That(shown.Max(plate => plate.worldBound.xMax), Is.LessThanOrEqualTo(row.worldBound.xMax - row.resolvedStyle.paddingRight + 0.5f), "the right edge of the switches, inside the row");
            Assert.That(SqueezedLabels(row), Is.Empty, "the switches whose words have less room than they need");
        }

        [Test]
        public void The_owner_s_list_shows_the_title_the_culture_plate_and_a_cell_for_each_entry_the_Example_first()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);
            var expected = new List<string> { "EXAMPLE" };
            for (int level = 1; level <= ListedLevelCount; level++)
            {
                expected.Add(Number(level));
            }

            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows at the start");
            Assert.That(Shows(host, StyleNames.Play), Is.False, "whether the play screen shows at the start");
            Assert.That(Texts(List(host), StyleNames.CodeTitle), Is.EqualTo(new[] { "COVERED", "LOT" }), "the list's title");
            Assert.That(Texts(List(host), StyleNames.ButtonLabel), Is.EqualTo(new[] { "CULTURE: DEVICE", "SETTINGS" }), "the list's plates with a label, which a navigator without a player shows no form plate among");
            Assert.That(Texts(List(host), StyleNames.CellNumber), Is.EqualTo(expected), "the entries' cells");
            Assert.That(Plates(List(host), StyleNames.LevelCell)[0].ClassListContains(StyleNames.CellWide), Is.True, "whether the Example's cell is two wide");
        }

        [Test]
        public void Level_1_s_cell_opens_slot_0_and_the_development_line_names_slot_0000()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);

            Click(simulate, host, List(host), StyleNames.LevelCell, 1);

            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "1" }), "the plate's number after Level 1's cell");
            Assert.That(DevLineOf(host), Does.StartWith("slot 0000 | par "), "the development line in Level 1");
            Assert.That(DevLineOf(host), Does.Match(" [|] cell [1-9][0-9]*$"), "the development line in Level 1, which ends at the lot's cell once the lot is laid out");
        }

        [Test]
        public void Home_on_the_play_screen_s_top_bar_then_Levels_on_the_leave_card_return_the_owner_to_the_list()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);
            Click(simulate, host, List(host), StyleNames.LevelCell, 0);
            bool playing = Shows(host, StyleNames.Play);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            ClickReading(simulate, host, LeaveCard(host), "LEVELS");

            Assert.That(playing, Is.True, "the premise: whether the play screen showed in the Example");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after Levels");
            Assert.That(Shows(host, StyleNames.Play), Is.False, "whether the play screen shows after Levels");
            Assert.That(DevLineOf(host), Does.StartWith(CultureInfo.CurrentCulture.Name + " | "), "the development line on the list, which starts at the culture");
        }

        [Test]
        public void Opening_the_Example_again_after_a_bump_shows_no_blocker_ring()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);
            Click(simulate, host, List(host), StyleNames.LevelCell, 0);
            Tap(simulate, host, ExampleBumper);
            bool ringed = Shows(host.Play.Scene, StyleNames.Blocker);

            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);
            ClickReading(simulate, host, LeaveCard(host), "LEVELS");
            Click(simulate, host, List(host), StyleNames.LevelCell, 0);

            Assert.That(ringed, Is.True, "the premise: whether the blocker ring showed after the bump");
            Assert.That(Shows(host.Play.Scene, StyleNames.Blocker), Is.False, "whether a blocker ring shows in the Example opened again");
        }

        /// <summary>The catalogue reports one problem per source in its reading order: the presentation file, then the Example.</summary>
        [Test]
        public void A_catalogue_that_did_not_load_shows_the_problem_screen_with_a_development_line_for_each_problem()
        {
            ScreenHost host = Show(new Navigator(LevelCatalogue.Load(new NoLevelTexts(), TestForm.A)), BuildKind.Development);

            Assert.That(Shows(host, StyleNames.Problems), Is.True, "whether the problem screen shows");
            Assert.That(Shows(host, StyleNames.LevelList), Is.False, "whether the level list shows");
            Assert.That(Texts(host, StyleNames.Message), Is.EqualTo(new[] { Copy.LevelsNotLoaded }), "the problem screen's sentence");
            Assert.That(Texts(host, StyleNames.ProblemLine), Is.EqualTo(new[] { "presentation: missing or unreadable", "example: text missing" }),
                "the problem screen's development lines");
        }

        [Test]
        public void The_problem_screen_s_words_keep_clear_of_its_sides()
        {
            ScreenHost host = Show(new Navigator(LevelCatalogue.Load(new NoLevelTexts(), TestForm.A)), BuildKind.Development);
            host.Pad(default);
            Settle(simulate, host);

            Rect screen = host.worldBound;
            IEnumerable<Rect> words = new[] { StyleNames.Message, StyleNames.ProblemLine }.SelectMany(name => ShownElements.WithClass(host, name)).Select(line => line.worldBound);

            Assert.That(words.Count(), Is.EqualTo(3), "the premise: the sentence and a line for each problem");
            Assert.That(words.Where(line => line.xMin < screen.xMin + 23.5f || line.xMax > screen.xMax - 23.5f), Is.Empty, "the lines less than 24 units from a side");
        }

        [Test]
        public void A_release_build_shows_no_development_line_no_culture_plate_and_no_problem_lines()
        {
            ScreenHost list = ShowShippedCatalogue(BuildKind.Release);
            List<string> listPlates = Texts(List(list), StyleNames.ButtonLabel);
            bool listDevLine = Shows(list, StyleNames.DevLine);
            list.RemoveFromHierarchy();

            ScreenHost problems = Show(new Navigator(LevelCatalogue.Load(new NoLevelTexts(), TestForm.A)), BuildKind.Release);

            Assert.That(listPlates, Is.EqualTo(new[] { "SETTINGS" }), "the list's plates with a label in a release build");
            Assert.That(listDevLine, Is.False, "whether a development line shows on the list of a release build");
            Assert.That(ShownElements.LabelTexts(problems), Is.EqualTo(new[] { Copy.LevelsNotLoaded }), "the problem screen's lines in a release build");
        }

        /// <summary>
        /// The plate sets the current, UI and default-thread cultures together; its third step puts back the four it found,
        /// which [HostileCulture] set to the run's culture before the screens were made.
        /// </summary>
        [Test]
        public void The_culture_plate_steps_tr_TR_sv_SE_and_the_device_s_culture_and_the_development_line_names_each()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);
            string device = CultureInfo.CurrentCulture.Name;
            var labels = new List<string>();
            var cultures = new List<string>();
            var lines = new List<string>();

            for (int step = 0; step < 3; step++)
            {
                ClickReading(simulate, host, List(host), CulturePlateLabel(host));
                labels.Add(CulturePlateLabel(host));
                cultures.Add(FourCultures());
                lines.Add(DevLineOf(host));
            }

            Assert.That(labels, Is.EqualTo(new[] { "CULTURE: TR-TR", "CULTURE: SV-SE", "CULTURE: DEVICE" }), "the culture plate after each click");
            Assert.That(cultures, Is.EqualTo(new[] { "tr-TR tr-TR tr-TR tr-TR", "sv-SE sv-SE sv-SE sv-SE", string.Join(" ", device, device, device, device) }),
                "the current, UI, default-thread and default-thread UI cultures after each click");
            Assert.That(lines[0], Does.StartWith("tr-TR | "), "the development line after the first click");
            Assert.That(lines[1], Does.StartWith("sv-SE | "), "the development line after the second click");
            Assert.That(lines[2], Does.StartWith(device + " | "), "the development line after the third click");
        }

        /// <summary>
        /// A device's four cultures need not agree, and its default-thread cultures are often unset. Each of the four comes
        /// back to its own place, through the device's step and through RestoreCultures, which GameRoot calls at its end.
        /// [HostileCulture] puts the run's cultures back after the test.
        /// </summary>
        [Test]
        public void The_device_s_step_and_RestoreCultures_put_each_of_four_different_cultures_back_in_its_own_place()
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("sv-SE");
            CultureInfo.DefaultThreadCurrentCulture = null;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            const string device = "tr-TR sv-SE none de-DE";
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);

            for (int step = 0; step < 3; step++)
            {
                ClickReading(simulate, host, List(host), CulturePlateLabel(host));
            }

            string afterTheDeviceStep = FourCultures();
            ClickReading(simulate, host, List(host), CulturePlateLabel(host));
            string afterOneMoreStep = FourCultures();
            host.RestoreCultures();
            Settle(simulate, host);

            Assert.That(afterTheDeviceStep, Is.EqualTo(device), "the current, UI, default-thread and default-thread UI cultures after the device's step");
            Assert.That(afterOneMoreStep, Is.EqualTo("tr-TR tr-TR tr-TR tr-TR"), "the four cultures after the next click");
            Assert.That(FourCultures(), Is.EqualTo(device), "the four cultures after RestoreCultures");
            Assert.That(CulturePlateLabel(host), Is.EqualTo("CULTURE: DEVICE"), "the culture plate after RestoreCultures");
        }

        [Test]
        public void Rules_on_the_list_shows_the_rules_cards_and_Back_returns_to_the_list()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);

            Click(simulate, host, List(host), StyleNames.Press4, 0);
            List<string> lines = Texts(host, StyleNames.RuleText);
            bool listWithTheRules = Shows(host, StyleNames.LevelList);
            Click(simulate, host, RulesView(host), StyleNames.Press4, 0);

            Assert.That(lines, Is.EqualTo(Copy.RulesLines(SlideBy.Drag)), "the rules' cards");
            Assert.That(Texts(host, StyleNames.RuleNumber).Count, Is.EqualTo(0), "the rule numbers shown after Back");
            Assert.That(listWithTheRules, Is.False, "whether the level list showed with the rules");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after Back");
            Assert.That(Shows(host, StyleNames.Rules), Is.False, "whether the rules show after Back");
        }

        /// <summary>
        /// The rules set as the prototype sets them (the fidelity review's issues 2, 11 and 23): the lines of rule 2, and of
        /// rule 8, the prototype's 7, break as Chrome's text-wrap: pretty breaks them, with no lone word on a last line; each
        /// rule's lines stand 21.3 units apart, the design's 15 units at a line-height of 1.42 (the panel rounds each line to
        /// whole units); and a one-line card is 54 units high, the badge's 3-unit shade outside its row as the prototype's
        /// shadow is.
        /// </summary>
        [Test]
        public void The_rules_break_and_space_their_lines_as_the_prototype_does_and_a_one_line_card_is_54_units_high()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);

            Click(simulate, host, List(host), StyleNames.Press4, 0);
            VisualElement rules = RulesView(host);
            List<Paragraph> texts = rules.Query<Paragraph>(className: StyleNames.RuleText).ToList();

            Assert.That(Lines(rules, StyleNames.RuleText, 1), Is.EqualTo(new[] { "Drag a piece out the way its nose", "points. It goes only if nothing is in", "its way." }), "rule 2's lines");
            Assert.That(
                Lines(rules, StyleNames.RuleText, 7),
                Is.EqualTo(new[] { "Press and hold a tarp to mark the", "colours it could be. Tap a colour", "under \"Still covered\" to outline the", "tarps with no marks or marked with", "that colour." }),
                "rule 8's lines");
            Assert.That(texts[7].layout.height, Is.EqualTo(5 * 21.3f).Within(0.5f), "rule 8's height, five lines of 21.3 units");
            Assert.That(Plates(rules, StyleNames.RuleCard)[0].layout.height, Is.EqualTo(54f).Within(0.01f), "rule 1's card, one line");
        }

        /// <summary>The second rule tells how a piece leaves as the player's setting has it (Q211): Slide by, a drag or a tap.</summary>
        [Test]
        public void The_rules_tell_a_player_whose_pieces_leave_by_a_tap_to_tap()
        {
            ScreenHost host = Show(TesterNavigator(5, out _), BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.HomeSettings);

            ClickReading(simulate, host, host.SettingsView, Copy.Caps(Copy.SlideByTap));
            host.ScriptShowRules();
            Settle(simulate, host);
            List<string> byTap = Texts(host, StyleNames.RuleText);
            host.ScriptHideRules();
            Settle(simulate, host);
            ClickReading(simulate, host, host.SettingsView, Copy.Caps(Copy.SlideByDrag));
            host.ScriptShowRules();
            Settle(simulate, host);

            Assert.That(byTap, Is.EqualTo(Copy.RulesLines(SlideBy.Tap)), "the rules once the pieces leave by a tap");
            Assert.That(Texts(host, StyleNames.RuleText), Is.EqualTo(Copy.RulesLines(SlideBy.Drag)), "the rules once they leave by a slide again");
        }

        /// <summary>On a display this short the rules need more height than they have: their cards scroll, and Back stays in view above them.</summary>
        [Test]
        public void On_a_short_display_the_rules_scroll_and_Back_stays_in_view()
        {
            panelSize = ShortPanel;
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);

            Click(simulate, host, List(host), StyleNames.Press4, 0);
            ScrollView scroll = host.Q<ScrollView>(className: StyleNames.RulesScroll);

            Assert.That(Plates(RulesView(host), StyleNames.Press4)[0].worldBound.yMax, Is.LessThanOrEqualTo(ShortPanel.y), "the foot of Back against the panel's");
            Assert.That(scroll.contentContainer.layout.height, Is.GreaterThan(scroll.contentViewport.layout.height), "the rules' cards' height against the scroll's view of them");
            Assert.That(scroll.worldBound.yMax, Is.LessThanOrEqualTo(ShortPanel.y + 0.5f), "the foot of the rules' scroll against the panel's");
        }

        [Test]
        public void A_tester_s_home_shows_the_next_level_and_PLAY_opens_it()
        {
            ScreenHost host = Show(TesterNavigator(5, out _), BuildKind.Release);

            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows");
            Assert.That(Texts(host.Home, StyleNames.LevelsHead), Is.EqualTo(new[] { "LEVELS", "LEVEL 5 OF " + Number(ListedLevelCount) }), "the home screen's levels head");
            Assert.That(Texts(host.Home, StyleNames.CellNumber), Is.EqualTo(new[] { "2", "3", "4", "5" }), "the home screen's level cells: the three before the next level, and the next (Q174)");
            Assert.That(Plates(host.Home, StyleNames.LevelCell).Select(cell => cell.ClassListContains(StyleNames.ToneOn)), Is.EqualTo(new[] { false, false, false, true }), "which cell is the next level's");
            Assert.That(Shows(host.Home, StyleNames.DoneNote), Is.False, "whether the note that the test is over shows");
            Assert.That(Texts(host.Home, StyleNames.PlayLine), Is.EqualTo(new[] { "LEVEL 5" }), "the line under PLAY: the next level (Q180)");
            Assert.That(Shows(host.Home, StyleNames.Ticket), Is.False, "whether design C's CAMPAIGN ticket shows on a phone");

            Click(simulate, host, host.Home, StyleNames.PlayButton);

            Assert.That(Shows(host, StyleNames.Play), Is.True, "whether the play screen shows after PLAY");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "5" }), "the plate's number after PLAY");
            Assert.That(Plates(TopBar(host), StyleNames.Press4).Count, Is.EqualTo(3), "the top bar's plates: Home, Rules and Restart");
        }

        /// <summary>
        /// A tester's home bar holds SETTINGS and Rules, whole and in that order inside the bar at 360 units, in both builds
        /// and with the play data: the tester's tag and TEST DATA, which left no room for SETTINGS there, are on the settings
        /// screen (Q170).
        /// </summary>
        [TestCase(BuildKind.Development)]
        [TestCase(BuildKind.Release)]
        public void A_tester_s_home_bar_holds_SETTINGS_and_Rules_whole_and_neither_the_tag_nor_TEST_DATA(BuildKind build)
        {
            var host = new ScreenHost(TesterNavigator(5, out _), build, Option.Some<IPlayDataChoice>(new AnsweredChoice()));
            rootVisualElement.Add(host);
            Settle(simulate, host);

            VisualElement bar = host.Home.Q(className: StyleNames.HomeBar) ?? throw new AssertionException("The home screen has no bar.");
            List<PlateButton> plates = Plates(bar, StyleNames.Press4);
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows");
            Assert.That(plates.Count, Is.EqualTo(2), "the home bar's plates");
            Assert.That(plates[0].ClassListContains(StyleNames.HomeSettings), Is.True, "whether the bar's first plate is SETTINGS");
            Assert.That(plates[1].ClassListContains(StyleNames.HomeBar), Is.True, "whether the bar's second plate is Rules");
            Assert.That(Texts(bar, StyleNames.ButtonLabel), Is.Empty, "the words of the home bar's plates, which show icons (Q174)");
            Assert.That(Texts(host.Home, StyleNames.TesterTag), Is.Empty, "the tester's tag on the home screen");
            Assert.That(plates[0].worldBound.xMax, Is.LessThanOrEqualTo(plates[1].worldBound.xMin + 0.5f), "SETTINGS's right edge, against Rules' left");
            Assert.That(plates[0].worldBound.xMin, Is.GreaterThanOrEqualTo(bar.worldBound.xMin - 0.5f), "SETTINGS's left edge, against the bar's");
            Assert.That(plates[1].worldBound.xMax, Is.LessThanOrEqualTo(bar.worldBound.xMax + 0.5f), "Rules' right edge, against the bar's");
            Assert.That(SqueezedLabels(bar), Is.Empty, "the home bar's words with less room than they need");
        }

        /// <summary>
        /// The owner's save opens their home screen (Q179), whose bar holds the LEVELS plate at its left, its grid and its
        /// word, as high as SETTINGS and Rules and whole inside the bar at 360 units, in both builds. LEVELS shows the level
        /// list, whose top row starts with the way back, left of the title, which keeps its words whole; the way back shows
        /// the home again, and neither keeps a save.
        /// </summary>
        [TestCase(BuildKind.Development)]
        [TestCase(BuildKind.Release)]
        public void The_owner_s_home_bar_holds_LEVELS_at_its_left_which_shows_the_list_whose_way_back_shows_the_home(BuildKind build)
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            var navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, build, Option.Some<IPlayDataChoice>(new AnsweredChoice()));
            rootVisualElement.Add(host);
            Settle(simulate, host);
            VisualElement bar = host.Home.Q(className: StyleNames.HomeBar) ?? throw new AssertionException("The home screen has no bar.");
            List<PlateButton> plates = Plates(bar, StyleNames.Press4);
            bool homeAtLaunch = Shows(host, StyleNames.Home);
            List<string> barWords = Texts(bar, StyleNames.ButtonLabel);
            List<string> barSqueezed = SqueezedLabels(bar);

            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            bool listShown = Shows(host, StyleNames.LevelList);
            VisualElement top = List(host).Q(className: StyleNames.ListBar) ?? throw new AssertionException("The level list has no top row.");
            List<PlateButton> topPlates = Plates(top, StyleNames.Press4);
            VisualElement title = top.Q(className: StyleNames.CodeTitle) ?? throw new AssertionException("The level list has no title.");
            List<string> topSqueezed = SqueezedLabels(top);
            Click(simulate, host, List(host), StyleNames.ListHome);

            Assert.That(homeAtLaunch, Is.True, "whether the owner's save opens the home screen");
            Assert.That(plates.Count, Is.EqualTo(3), "the owner's home bar's plates");
            Assert.That(plates[0].ClassListContains(StyleNames.HomeLevels), Is.True, "whether the bar's first plate is LEVELS");
            Assert.That(barWords, Is.EqualTo(new[] { "LEVELS" }), "the words of the home bar's plates");
            Assert.That(plates[0].worldBound.xMin, Is.GreaterThanOrEqualTo(bar.worldBound.xMin - 0.5f), "LEVELS's left edge, against the bar's");
            Assert.That(plates[0].worldBound.xMax, Is.LessThan(plates[1].worldBound.xMin), "LEVELS's right edge, left of SETTINGS");
            Assert.That(plates[0].worldBound.height, Is.EqualTo(plates[1].worldBound.height).Within(0.5f), "LEVELS's height, against SETTINGS's");
            Assert.That(barSqueezed, Is.Empty, "the home bar's words with less room than they need");
            Assert.That(listShown, Is.True, "whether LEVELS shows the level list");
            Assert.That(topPlates.Count, Is.EqualTo(2), "the plates of the list's top row");
            Assert.That(topPlates[0].ClassListContains(StyleNames.ListHome), Is.True, "whether the top row's first plate is the way back");
            Assert.That(topPlates[0].worldBound.xMax, Is.LessThanOrEqualTo(title.worldBound.xMin + 0.5f), "the way back's right edge, against the title's left");
            Assert.That(title.worldBound.xMax, Is.LessThanOrEqualTo(topPlates[1].worldBound.xMin + 0.5f), "the title's right edge, against Rules' left");
            Assert.That(topSqueezed, Is.Empty, "the top row's words with less room than they need");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the way back shows the home again");
            Assert.That(Shows(host, StyleNames.LevelList), Is.False, "whether the list shows after the way back");
            Assert.That(saves.Written, Is.Empty, "the saves written");
        }

        /// <summary>The attract lot's own motions run apart from the home screen's loops, which load it.</summary>
        [Test]
        public void The_tester_s_home_screen_plays_its_attract_lot()
        {
            var host = new ScreenHost(TesterNavigator(5, out _), BuildKind.Release);
            rootVisualElement.Add(host);
            for (int frame = 0; frame < 3; frame++)
            {
                simulate.FrameUpdate();
            }

            int before = PiecesIn(host.Home.Scene);
            for (int step = 0; step < 20; step++)
            {
                host.Advance(250f);
            }

            Assert.That(before, Is.GreaterThan(0), "the premise: the pieces in the attract lot once it is laid out");
            Assert.That(PiecesIn(host.Home.Scene), Is.LessThan(before), "the pieces left in the attract lot five seconds on");
        }

        /// <summary>
        /// The attract lot, which only wins, paints no picture of its floor's veil ahead of a fade: none in the frames it
        /// stands laid out, where the play screen's veil paints its whole picture.
        /// </summary>
        [Test]
        public void The_attract_lot_s_floor_veil_paints_no_picture_ahead_of_a_fade()
        {
            var host = new ScreenHost(TesterNavigator(5, out _), BuildKind.Release);
            rootVisualElement.Add(host);
            for (int frame = 0; frame < 120; frame++)
            {
                simulate.FrameUpdate();
            }

            FloorVeil veil = host.Home.Scene.FloorVeilShown;
            Assert.That(host.Home.Scene.Geometry.HasValue, Is.True, "the premise: the attract lot is laid out");
            Assert.That(veil.RowsPainted, Is.Zero, "rows of a picture the attract lot's veil painted");
            Assert.That(veil.PicturesPainted, Is.Zero, "pictures the attract lot's veil painted");
        }

        [Test]
        public void The_cells_of_the_next_level_and_of_the_passed_levels_take_a_press_on_the_home_screen()
        {
            ScreenHost host = Show(TesterNavigator(5, out _), BuildKind.Release);

            List<PickingMode> picking = Plates(host.Home, StyleNames.LevelCell).Select(cell => cell.Face.pickingMode).ToList();
            Click(simulate, host, host.Home, StyleNames.LevelCell, 3);

            Assert.That(picking, Is.EqualTo(Enumerable.Repeat(PickingMode.Position, 4)), "the picking of the faces of Levels 2 to 5");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "5" }), "the plate's number after a press on the next level's cell");
        }

        [Test]
        public void A_tester_s_win_card_plays_the_level_again_or_the_next_one()
        {
            ScreenHost host = Show(TesterNavigator(5, out Navigator navigator), BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.PlayButton);

            WinTheLevelInPlay(host, navigator);
            List<string> plates = Texts(Plates(host.Play, StyleNames.WinCard)[0], StyleNames.ButtonLabel);
            ClickReading(simulate, host, host.Play, "PLAY AGAIN");
            List<string> again = Texts(host.Play, StyleNames.PlateNumber);
            bool cardOnceAgain = Shows(host.Play, StyleNames.Card);
            WinTheLevelInPlay(host, navigator);
            ClickReading(simulate, host, host.Play, "NEXT LEVEL");

            Assert.That(plates, Is.EqualTo(new[] { "NEXT LEVEL", "PLAY AGAIN" }), "the win card's plates");
            Assert.That(again, Is.EqualTo(new[] { "5" }), "the plate's number after Play again");
            Assert.That(cardOnceAgain, Is.False, "whether an end card shows after Play again");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "6" }), "the plate's number after Next level");
            Assert.That(Plates(TopBar(host), StyleNames.Press4).Count, Is.EqualTo(3), "the top bar's plates on the next level: Home, Rules and Restart");
        }

        /// <summary>
        /// The home screen's level cells show the stars the save keeps for the levels won (P12 item 5's win screen): from the
        /// launch, and a win's own once the tester is home again.
        /// </summary>
        [Test]
        public void A_tester_s_home_cells_show_the_stars_the_save_keeps_from_the_launch_and_a_win_s_once_home()
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("K7Q2MU does not parse as a tester's code.");
            TestSave save = TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(5)).WithLevelWon(new LevelNumber(4), StarRating.Two);
            var navigator = new Navigator(new MemorySaves(save), form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            ScreenHost host = Show(navigator, BuildKind.Release);
            List<string> cellsAtLaunch = Texts(host.Home, StyleNames.CellNumber);
            List<int> starsAtLaunch = StarsInCells(host);

            Click(simulate, host, host.Home, StyleNames.PlayButton);
            WinTheLevelInPlay(host, navigator);
            Click(simulate, host, TopBar(host), StyleNames.Press4, 0);

            Assert.That(cellsAtLaunch, Is.EqualTo(new[] { "2", "3", "4", "5" }), "the home screen's level cells at launch");
            Assert.That(starsAtLaunch, Is.EqualTo(new[] { 0, 0, 2, 0 }), "the stars each cell shows at launch");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows after Home");
            Assert.That(Texts(host.Home, StyleNames.CellNumber), Is.EqualTo(new[] { "3", "4", "5", "6" }), "the home screen's level cells after the win");
            Assert.That(StarsInCells(host), Is.EqualTo(new[] { 0, 2, 3, 0 }), "the stars each cell shows after Level 5 was won at its par");
        }

        [Test]
        public void A_tester_s_fail_card_has_Retry_and_Home_and_Retry_plays_the_level_again()
        {
            ScreenHost host = Show(TesterNavigator(1, out _), BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.PlayButton);

            SlideAll(simulate, host, LevelOneLosingOrder);

            Assert.That(Texts(Plates(host.Play, StyleNames.FailCard)[0], StyleNames.ButtonLabel), Is.EqualTo(new[] { "RETRY", "HOME" }), "the fail card's plates");
            Assert.That(Plates(TopBar(host), StyleNames.Press4).Count, Is.EqualTo(3), "the top bar's plates after a tester's fail: Home, Rules and Restart");
            ClickReading(simulate, host, host.Play, "RETRY");
            Assert.That(Shows(host.Play, StyleNames.Card), Is.False, "whether an end card shows after Retry");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "1" }), "the plate's number after Retry");
            Assert.That(Tiles(host).Count, Is.EqualTo(host.Play.Navigator().Screen is AppScreen.Playing playing ? playing.Session.Entry.Level.VehicleCount : -1), "the pieces in the lot after Retry");
        }

        /// <summary>Testers have no Insight (P12 item 4): on a covered level its place stays empty, so Mark and the bays free do not move.</summary>
        [Test]
        public void A_tester_s_covered_level_shows_Mark_but_no_Insight()
        {
            ScreenHost host = Show(TesterNavigator(13, out _), BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.PlayButton);

            List<PlateButton> boosters = Plates(host.Play, StyleNames.Booster);

            Assert.That(Shows(host.Play, StyleNames.Ledger), Is.True, "the premise: whether Level 13 of form B is covered, with its ledger");
            Assert.That(boosters.Count, Is.EqualTo(2), "the booster plates laid out: Insight's place and Mark");
            Assert.That(boosters[0].resolvedStyle.visibility, Is.EqualTo(Visibility.Hidden), "Insight's visibility for a tester");
            Assert.That(boosters[1].resolvedStyle.visibility, Is.EqualTo(Visibility.Visible), "Mark's visibility for a tester");
        }

        [Test]
        public void After_the_last_level_the_home_screen_says_the_test_is_over_without_PLAY()
        {
            ScreenHost host = Show(TesterNavigator(ListedLevelCount + 1, out _), BuildKind.Release);

            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows");
            Assert.That(Texts(host.Home, StyleNames.DoneNote), Is.EqualTo(new[] { Copy.TestDone }), "the note that the test is over");
            Assert.That(Texts(host.Home, StyleNames.LevelsHead), Is.EqualTo(new[] { "LEVELS", Copy.AllPlayedLine(ListedLevelCount) }), "the home screen's levels head");
            Assert.That(Plates(host.Home, StyleNames.PlayButton), Is.Empty, "the PLAY plates shown");
        }

        [Test]
        public void The_owner_s_list_shows_the_pack_plate_which_goes_through_the_packs_with_a_cell_for_each_level()
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            ScreenHost host = Show(new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner), BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);

            List<string> formA = Texts(List(host), StyleNames.ButtonLabel);
            ClickReading(simulate, host, List(host), "FORM: A");
            List<string> formB = Texts(List(host), StyleNames.ButtonLabel);
            ClickReading(simulate, host, List(host), "FORM: B");
            List<string> campaign = Texts(List(host), StyleNames.ButtonLabel);
            int cells = List(host).Query(className: StyleNames.LevelCell).ToList().Count;
            ClickReading(simulate, host, List(host), "CAMPAIGN");

            Assert.That(formA, Is.EqualTo(new[] { "FORM: A", "SETTINGS" }), "the list's plates with a label");
            Assert.That(formB, Is.EqualTo(new[] { "FORM: B", "SETTINGS" }), "the list's plates after the switch");
            Assert.That(campaign, Is.EqualTo(new[] { "CAMPAIGN", "SETTINGS" }), "the list's plates after the second switch");
            Assert.That(cells, Is.EqualTo(1084), "the cells of the campaign's list, the Example's and one for each level");
            Assert.That(Texts(List(host), StyleNames.ButtonLabel), Is.EqualTo(formA), "the list's plates after the third switch");
            Assert.That(saves.Written.Count, Is.EqualTo(3), "the saves written");
        }

        [Test]
        public void HOME_on_a_tester_s_fail_card_then_on_the_leave_card_returns_to_the_home_screen()
        {
            ScreenHost host = Show(TesterNavigator(1, out _), BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.PlayButton);
            SlideAll(simulate, host, LevelOneLosingOrder);

            ClickReading(simulate, host, Plates(host.Play, StyleNames.FailCard)[0], "HOME");
            ClickReading(simulate, host, LeaveCard(host), "HOME");

            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows after the leave card's HOME");
            Assert.That(Shows(host, StyleNames.Play), Is.False, "whether the play screen shows after it");
        }

        /// <summary>A tester's last level: once it is won no level follows, so the win card's first plate reads HOME, with no arrow, and leaves to the home screen, which says the test is over.</summary>
        [Test]
        public void A_tester_s_win_of_the_last_level_offers_HOME_which_leaves_to_the_home_screen()
        {
            ScreenHost host = Show(TesterNavigator(ListedLevelCount, out Navigator navigator), BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.PlayButton);

            WinTheLevelInPlay(host, navigator);
            PlateButton card = Plates(host.Play, StyleNames.WinCard)[0];
            List<string> labels = Texts(card, StyleNames.ButtonLabel);
            bool arrow = card.Query<IconFigure>().ToList().Any(ShownElements.IsShown);
            ClickReading(simulate, host, card, "HOME");

            Assert.That(labels, Is.EqualTo(new[] { "HOME", "PLAY AGAIN" }), "the win card's plates after the last level");
            Assert.That(arrow, Is.False, "whether HOME shows the next level's arrow");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows after HOME");
            Assert.That(Texts(host.Home, StyleNames.DoneNote), Is.EqualTo(new[] { Copy.TestDone }), "the note that the test is over");
        }

        /// <summary>
        /// On a wide window, as PlayMode's editor window is (1067 x 800 units), the last level won leaves through HOME to design
        /// C's menu, which settles with the note in the ticket's and PLAY's place (Q180).
        /// </summary>
        [Test]
        public void On_a_wide_window_the_last_level_s_HOME_leaves_to_C_s_menu_with_the_note()
        {
            pixelsPerPoint = 0.6f;
            panelSize = new Vector2(1067, 800);
            ScreenHost host = Show(TesterNavigator(ListedLevelCount, out Navigator navigator), BuildKind.Release);
            Click(simulate, host, host.Home, StyleNames.PlayButton);

            WinTheLevelInPlay(host, navigator);
            ClickReading(simulate, host, Plates(host.Play, StyleNames.WinCard)[0], "HOME");

            Assert.That(host.ClassListContains(StyleNames.LayoutWide), Is.True, "whether the screens show the wide layout");
            Assert.That(Texts(host.Home, StyleNames.DoneNote), Is.EqualTo(new[] { Copy.TestDone }), "the note that the test is over");
            Assert.That(Plates(host.Home, StyleNames.PlayButton), Is.Empty, "the PLAY plates shown");
        }

        /// <summary>
        /// The list fades out under the play screen for 420 ms once a cell opens a level: through the empty spots of the new
        /// screen it takes no touch, so a second tap where another cell stood opens nothing else.
        /// </summary>
        [Test]
        public void The_screen_that_is_leaving_takes_no_touch_while_it_fades_out()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);
            List<PlateButton> cells = Plates(List(host), StyleNames.LevelCell);

            simulate.Click(cells[1]);
            simulate.FrameUpdate();
            bool fading = List(host).resolvedStyle.display == DisplayStyle.Flex;
            List<VisualElement?> picked = cells.Skip(2).Select(cell => (VisualElement?)host.panel.Pick(cell.worldBound.center)).ToList();
            List<PlateButton> underEmptySpots = cells.Skip(2).Where((cell, place) => picked[place] is null || !host.Play.Contains(picked[place]!)).ToList();
            simulate.Click(underEmptySpots[0].worldBound.center);
            Settle(simulate, host);

            Assert.That(fading, Is.True, "the premise: whether the list still showed, fading out, a frame into the 420 ms change");
            Assert.That(underEmptySpots.Count, Is.GreaterThan(0), "the premise: the list's cells under an empty spot of the play screen");
            Assert.That(picked.Count(element => element is not null && List(host).Contains(element)), Is.EqualTo(0), "the list's elements a pointer picks while it fades out");
            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "1" }), "the level in play: Level 1, whose cell was clicked first");
        }

        [Test]
        public void The_rules_opened_from_the_list_tell_no_level_covered()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);
            var told = new List<bool>();
            host.PlayCovered += covered => told.Add(covered);

            Click(simulate, host, List(host), StyleNames.Press4, 0);
            Click(simulate, host, RulesView(host), StyleNames.Press4, 0);

            Assert.That(told, Is.Empty, "what the host told of a level covered, with no level in play");
        }

        /// <summary>
        /// The game launched straight onto a tester's home makes its screens before any layout; the layout starts the attract
        /// lot's run, and its first cycle plays the lot once, one touch ring at a time, as every later cycle does.
        /// </summary>
        [Test]
        public void At_a_launch_onto_the_home_screen_the_first_attract_cycle_plays_the_lot_once()
        {
            var host = new ScreenHost(TesterNavigator(5, out _), BuildKind.Release);
            rootVisualElement.Add(host);
            for (int frame = 0; frame < 3; frame++)
            {
                simulate.FrameUpdate();
            }

            int most = 0;
            int seen = 0;
            for (int step = 0; step < 40; step++)
            {
                host.Advance(100f);
                int rings = host.Home.Scene.Query<FlashFigure>().ToList().Count;
                most = System.Math.Max(most, rings);
                seen += rings > 0 ? 1 : 0;
            }

            Assert.That(seen, Is.GreaterThan(0), "the premise: the steps in the first four seconds with a touch ring");
            Assert.That(most, Is.EqualTo(1), "the most touch rings the attract lot showed at once");
        }

        [Test]
        public void The_screens_read_every_colour_of_their_ink_from_the_game_s_sheet()
        {
            ScreenHost host = ShowShippedCatalogue(BuildKind.Development);

            Assert.That(host.Ink.IsResolved, Is.True, "whether the screens' ink is read from the sheet");
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>The current, UI, default-thread and default-thread UI cultures' names, "none" for an unset one.</summary>
        private static string FourCultures() => string.Join(" ", CultureInfo.CurrentCulture.Name, CultureInfo.CurrentUICulture.Name,
            NameOf(CultureInfo.DefaultThreadCurrentCulture), NameOf(CultureInfo.DefaultThreadCurrentUICulture));

        /// <summary>A culture's name, or "none" for a default-thread culture that is unset.</summary>
        private static string NameOf(CultureInfo? culture) => culture is null ? "none" : culture.Name;

        /// <summary>The pieces standing in a stage's lot: the figures of lot pieces, which a piece's flight takes away when it lands.</summary>
        private static int PiecesIn(VisualElement scene) => scene.Query<PieceFigure>().ToList().Count(figure => figure.Id.HasValue);

        private static LevelListView List(ScreenHost host) => host.Q<LevelListView>() ?? throw new AssertionException("The host holds no level list.");

        private static VisualElement RulesView(ScreenHost host) => host.Q(className: StyleNames.Rules) ?? throw new AssertionException("The host holds no rules.");

        /// <summary>The play screen's top bar: Home, the plate, Rules and Restart.</summary>
        private static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        /// <summary>The label of the one shown culture plate.</summary>
        private static string CulturePlateLabel(ScreenHost host)
        {
            List<string> labels = Texts(List(host), StyleNames.ButtonLabel).Where(label => label.StartsWith(CulturePlateStart, System.StringComparison.Ordinal)).ToList();
            Assert.That(labels.Count, Is.EqualTo(1), "the culture plates shown");
            return labels[0];
        }

        private static string DevLineOf(ScreenHost host)
        {
            List<string> lines = Texts(host, StyleNames.DevLine);
            Assert.That(lines.Count, Is.EqualTo(1), "the development lines shown");
            return lines[0];
        }

        /// <summary>The stars lit in each of the home screen's level cells, in order.</summary>
        private static List<int> StarsInCells(ScreenHost host) =>
            Plates(host.Home, StyleNames.LevelCell).Select(cell => cell.Query(className: StyleNames.Star).Where(star => star.ClassListContains(StyleNames.Won)).ToList().Count).ToList();

        /// <summary>A navigator over the shipped forms whose save is a tester's (code K7Q2MU, form B) at this next level.</summary>
        private static Navigator TesterNavigator(int next, out Navigator navigator)
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("K7Q2MU does not parse as a tester's code.");
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(next)));
            navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            return navigator;
        }

        /// <summary>Wins the level in play by sliding its pieces out in the winning order the engine's par search finds.</summary>
        private void WinTheLevelInPlay(ScreenHost host, Navigator navigator)
        {
            if (!(navigator.Screen is AppScreen.Playing playing))
            {
                throw new AssertionException("No level is in play.");
            }

            LotLevel level = playing.Session.Entry.Level;
            if (!(LotSolver.PeakPar(level, level.Bays.AsCapacity, new NodeBudget(200000)) is PeakParResult.Found found))
            {
                throw new AssertionException("The par search found no winning order.");
            }

            foreach (Exit exit in found.Path)
            {
                Slide(simulate, host, exit.Piece.Value);
            }

            Assert.That(playing.Session.Outcome, Is.InstanceOf<Outcome.Won>(), "the outcome after the winning order");
        }

        private ScreenHost ShowShippedCatalogue(BuildKind build) => Show(new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A)), build);

        /// <summary>The screens of the navigator, where it starts them, in the panel, with every motion played out.</summary>
        private ScreenHost Show(Navigator navigator, BuildKind build)
        {
            var host = new ScreenHost(navigator, build);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }

        /// <summary>A host that holds no text at all, so the catalogue cannot read its presentation file.</summary>
        private sealed class NoLevelTexts : ILevelTexts
        {
            public Option<string> Read(LevelTextName name) => Option.None<string>();
        }

        /// <summary>A player's kept answer to the play data's consent, playing without sending, so that no consent screen covers the list.</summary>
        private sealed class AnsweredChoice : IPlayDataChoice
        {
            public Option<PlayDataConsent> Consent { get; } =
                Option.Some<PlayDataConsent>(new PlayDataConsent.NotSending(PlayDataConsent.CurrentNotice, new UtcInstant(1_796_000_000)));

            public void SendMyPlayData() => throw new AssertionException("The list asks for no answer.");

            public void PlayWithoutSending() => throw new AssertionException("The list asks for no answer.");

            public void StopAndDelete() => throw new AssertionException("The list asks for no answer.");
        }
    }
}
