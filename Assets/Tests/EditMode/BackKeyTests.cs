using System.Collections.Generic;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// Android's Back (Q200), as the screens take it (ScreenHost.Back), in a 360 x 800 panel with the game's theme: over a
    /// level it brings the leave card, and Back again takes the card away; it closes the mark sheet, Insight's picking and
    /// the mark mode before it leaves; it closes the rules and the settings; it takes the owner's level list home; and on
    /// the home screen, which has nothing behind it, it is not taken, so the game goes to the background. While the pieces
    /// of a level just opened drop in, the lot takes no press, so the second tap of a double tap on the plate that opened
    /// it makes no move.
    /// </summary>
    [HostileCulture]
    public sealed class BackKeyTests : UITestFixture
    {
        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        /// <summary>A test that steps the panel's frames 16 ms at a time leaves the framework's own frame for the next.</summary>
        [TearDown]
        public void PutTheSimulatedFrameBack() => simulate.ResetTimePerSimulatedFrameToDefault();

        [Test]
        public void Back_over_a_level_shows_the_leave_card_and_Back_again_returns_to_the_level()
        {
            ScreenHost host = TesterPlaying(5, out Navigator navigator);

            bool taken = host.Back();
            Settle(simulate, host);
            bool cardShown = Shows(host.Play, StyleNames.LeaveCard);
            bool takenAgain = host.Back();
            Settle(simulate, host);

            Assert.That(taken, Is.True, "whether the screens took Back over the level");
            Assert.That(cardShown, Is.True, "whether the leave card came");
            Assert.That(takenAgain, Is.True, "whether the screens took Back over the leave card");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.False, "whether the leave card still shows after Back again");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Playing>(), "the screen after Back twice");
        }

        [Test]
        public void Back_closes_the_mark_sheet_and_brings_no_leave_card()
        {
            ScreenHost host = ShowExample(out _);
            Hold(simulate, host, 3);
            bool open = Shows(host.Play, StyleNames.Sheet);

            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(open, Is.True, "the premise: whether the mark sheet opened");
            Assert.That(taken, Is.True, "whether the screens took Back over the sheet");
            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.False, "whether the mark sheet still shows after Back");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.False, "whether the leave card came");
        }

        [Test]
        public void Back_cancels_Insight_s_picking_and_brings_no_leave_card()
        {
            ScreenHost host = ShowExample(out _);
            Click(simulate, host, host.Play, StyleNames.Booster, 0);
            List<string> picking = Texts(host.Play, StyleNames.BoosterCaption);

            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(picking, Is.EqualTo(new[] { "CANCEL", "MARK" }), "the premise: the boosters' captions while Insight picks");
            Assert.That(taken, Is.True, "whether the screens took Back while Insight picked");
            Assert.That(Texts(host.Play, StyleNames.BoosterCaption), Is.EqualTo(new[] { "INSIGHT", "MARK" }), "the boosters' captions after Back");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.False, "whether the leave card came");
        }

        [Test]
        public void Back_turns_the_mark_mode_off_and_brings_no_leave_card()
        {
            ScreenHost host = ShowExample(out _);
            Click(simulate, host, host.Play, StyleNames.Booster, 1);
            bool marking = host.Play.Scene.MarkMode;

            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(marking, Is.True, "the premise: whether Mark turned the mark mode on");
            Assert.That(taken, Is.True, "whether the screens took Back in the mark mode");
            Assert.That(host.Play.Scene.MarkMode, Is.False, "whether the mark mode is still on after Back");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.False, "whether the leave card came");
        }

        [Test]
        public void Back_closes_the_rules_over_a_level_and_brings_no_leave_card()
        {
            ScreenHost host = TesterPlaying(5, out Navigator navigator);
            host.ScriptShowRules();
            Settle(simulate, host);
            bool rules = Shows(host, StyleNames.Rules);

            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(rules, Is.True, "the premise: whether the rules showed");
            Assert.That(taken, Is.True, "whether the screens took Back over the rules");
            Assert.That(Shows(host, StyleNames.Rules), Is.False, "whether the rules still show after Back");
            Assert.That(Shows(host.Play, StyleNames.LeaveCard), Is.False, "whether the leave card came");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Playing>(), "the screen after Back");
        }

        [Test]
        public void Back_closes_the_settings_and_on_the_home_screen_is_not_taken()
        {
            ScreenHost host = TesterHome(5, out Navigator navigator);
            Click(simulate, host, host.Home, StyleNames.HomeSettings);
            bool settings = ShownElements.IsShown(host.SettingsView);

            bool taken = host.Back();
            Settle(simulate, host);
            bool settingsAfter = ShownElements.IsShown(host.SettingsView);
            bool takenOnHome = host.Back();
            Settle(simulate, host);

            Assert.That(settings, Is.True, "the premise: whether the settings showed");
            Assert.That(taken, Is.True, "whether the screens took Back over the settings");
            Assert.That(settingsAfter, Is.False, "whether the settings still show after Back");
            Assert.That(takenOnHome, Is.False, "whether the screens took Back on the home screen");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Home>(), "the screen after Back on the home screen");
            Assert.That(ShownElements.IsShown(host.Home), Is.True, "whether the home screen shows after Back on it");
        }

        [Test]
        public void Back_on_the_owner_s_level_list_goes_home()
        {
            var navigator = new Navigator(new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A))), Catalogue, TestOwner);
            ScreenHost host = Shown(navigator);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            bool onTheList = navigator.Screen is AppScreen.LevelList;

            bool taken = host.Back();
            Settle(simulate, host);

            Assert.That(onTheList, Is.True, "the premise: whether LEVELS showed the level list");
            Assert.That(taken, Is.True, "whether the screens took Back on the owner's level list");
            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Home>(), "the screen after Back on the level list");
            Assert.That(ShownElements.IsShown(host.Home), Is.True, "whether the home screen shows after Back");
        }

        [Test]
        public void A_slide_while_the_pieces_drop_in_makes_no_move_and_one_after_they_land_does()
        {
            var navigator = new Navigator(Catalogue(TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            for (int frame = 0; frame < 10 && !Tiles(host).Contains(0); frame++)
            {
                simulate.FrameUpdate(0.016);
            }

            bool dropping = Tiles(host).Contains(0) && TileOf(host, 0).Opacity < 1f;

            host.Play.Scene.ScriptSlide(new PieceId(0));
            Settle(simulate, host);
            int movesFromTheDrop = Session(navigator).MovesMade.Value;
            Slide(simulate, host, 0);

            Assert.That(dropping, Is.True, "the premise: whether piece 0 was still dropping in when it was slid");
            Assert.That(movesFromTheDrop, Is.EqualTo(0), "the moves made by a slide while the pieces dropped in");
            Assert.That(Session(navigator).MovesMade.Value, Is.EqualTo(1), "the moves made by a slide once they landed");
        }

        /// <summary>A tester's screens on form B with Level <paramref name="next"/> next, on the home screen.</summary>
        private ScreenHost TesterHome(int next, out Navigator navigator)
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("K7Q2MU does not parse as a tester's code.");
            navigator = new Navigator(new MemorySaves(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(next))), Catalogue, TestOwner);
            return Shown(navigator);
        }

        /// <summary>A tester's screens on form B with Level <paramref name="next"/> next, played from the home screen.</summary>
        private ScreenHost TesterPlaying(int next, out Navigator navigator)
        {
            ScreenHost host = TesterHome(next, out navigator);
            Click(simulate, host, host.Home, StyleNames.PlayButton);
            return host;
        }

        /// <summary>The owner's Example on form A, its pieces landed.</summary>
        private ScreenHost ShowExample(out Navigator navigator)
        {
            navigator = new Navigator(Catalogue(TestForm.A));
            navigator.Open(0);
            return Shown(navigator);
        }

        private ScreenHost Shown(Navigator navigator)
        {
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }

        private static CatalogueResult Catalogue(TestForm form) => LevelCatalogue.Load(new ResourcesLevelTexts(), form);

        private static GameSession Session(Navigator navigator) =>
            navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is in play.");
    }
}
