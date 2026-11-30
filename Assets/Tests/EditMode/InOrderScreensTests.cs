using System.Collections.Generic;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// A tester's screens in Unity's UI (P12): the home screen shows the next level of the form's levels and Play, which
    /// opens it with Home in place of Levels; the win card has no Play again; after the last level the home screen says
    /// the test is over, without Play. The owner's level list shows the form button, which switches forms.
    /// </summary>
    [HostileCulture]
    public sealed class InOrderScreensTests : UITestFixture
    {
        /// <summary>The panel updates a click needs: the repaint's styles, the layout, and the layout a geometry change makes.</summary>
        private const int UpdatesToSettle = 3;

        /// <summary>The levels engine-sync.txt records for each form; a sync that changes the count changes this.</summary>
        private const int FormLevels = 91;

        private static readonly Vector2 PhonePanel = new Vector2(360, 800);

        private static readonly OwnerCode TestOwner = new OwnerCode(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>The navigator of the screens shown last.</summary>
        private Navigator? _navigator;

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [Test]
        public void The_home_screen_shows_the_next_level_and_Play_opens_it_with_Home_for_Levels()
        {
            ScreenHost host = Show(TesterSave(5));

            List<VisualElement> homes = ShownElements.WithClass(host, StyleNames.Home);
            Assert.That(homes.Count, Is.EqualTo(1), "the home screens shown");
            Assert.That(ShownElements.LabelTexts(homes[0]), Is.EqualTo(new[] { Copy.GameTitle, "Level 5 of " + FormLevels }), "the home screen's lines");
            Assert.That(ShownElements.ButtonTexts(homes[0]), Is.EqualTo(new[] { Copy.Play, Copy.RulesButton }), "the home screen's buttons");

            ClickButton(host, Copy.Play);

            Assert.That(ShownTexts(host, StyleNames.Title), Is.EqualTo(new[] { "Level 5" }), "the title after Play");
            Assert.That(ShownButtonTexts(host), Does.Contain(Copy.Home), "the top bar's buttons after Play");
            Assert.That(ShownButtonTexts(host), Does.Not.Contain(Copy.Levels), "the top bar's buttons after Play");
        }

        [Test]
        public void A_tester_s_win_card_has_Next_level_and_Home_but_no_Play_again()
        {
            ScreenHost host = Show(TesterSave(5));
            ClickButton(host, Copy.Play);

            WinTheLevelInPlay(host);

            VisualElement card = TheShownCard(host);
            Assert.That(ShownElements.ButtonTexts(card), Is.EqualTo(new[] { Copy.NextLevel, Copy.Home }), "the win card's buttons");
            ClickButton(host, Copy.NextLevel);
            Assert.That(ShownTexts(host, StyleNames.Title), Is.EqualTo(new[] { "Level 6" }), "the title after Next level");
        }

        [Test]
        public void After_the_last_level_the_home_screen_says_the_test_is_over_without_Play()
        {
            ScreenHost host = Show(TesterSave(FormLevels + 1));

            List<VisualElement> homes = ShownElements.WithClass(host, StyleNames.Home);
            Assert.That(homes.Count, Is.EqualTo(1), "the home screens shown");
            Assert.That(ShownElements.LabelTexts(homes[0]), Is.EqualTo(new[] { Copy.GameTitle, Copy.TestDone }), "the home screen's lines");
            Assert.That(ShownElements.ButtonTexts(homes[0]), Is.EqualTo(new[] { Copy.RulesButton }), "the home screen's buttons");
        }

        [Test]
        public void The_owner_s_level_list_shows_the_form_button_which_switches_forms()
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            ScreenHost host = Show(saves);

            Assert.That(ShownButtonTexts(host), Does.Contain(Copy.FormButton(TestForm.A)), "the list's buttons");
            ClickButton(host, Copy.FormButton(TestForm.A));

            Assert.That(ShownButtonTexts(host), Does.Contain(Copy.FormButton(TestForm.B)), "the list's buttons after the switch");
            Assert.That(saves.Written.Count, Is.EqualTo(1), "the saves written");
        }

        private static MemorySaves TesterSave(int next)
        {
            TesterCode code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? parsed) ? parsed : throw new AssertionException("no code");
            return new MemorySaves(new TestSave(new TestPlayer.Tester(code), new LevelNumber(next)));
        }

        private ScreenHost Show(ITestSaves saves)
        {
            _navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(_navigator, BuildKind.Release);
            rootVisualElement.Add(host);
            Settle();
            return host;
        }

        /// <summary>Wins the level in play by clicking its tiles in the winning order the engine's par search finds.</summary>
        private void WinTheLevelInPlay(ScreenHost host)
        {
            if (!(_navigator?.Screen is AppScreen.Playing playing))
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
                // The tile layer holds one tile for each vehicle, in PieceId order.
                List<VisualElement> tiles = host.Query(className: StyleNames.Tile).ToList();
                Assert.That(tiles.Count, Is.EqualTo(level.VehicleCount), "the tiles the tile layer holds, one for each vehicle");
                Assert.That(ShownElements.IsShown(tiles[exit.Piece.Value]), Is.True, "whether the tile of the next vehicle of the winning order is shown to be clicked");
                simulate.Click(tiles[exit.Piece.Value]);
                Settle();
            }

            Assert.That(playing.Session.Outcome, Is.InstanceOf<PuzzleCore.Rules.Outcome.Won>(), "the outcome after the winning order");
        }

        private void ClickButton(ScreenHost host, string text)
        {
            foreach (Button button in ShownElements.OfType<Button>(host))
            {
                if (button.text == text)
                {
                    simulate.Click(button);
                    Settle();
                    return;
                }
            }

            throw new AssertionException("No shown button reads " + text + ".");
        }

        private void Settle()
        {
            for (int update = 0; update < UpdatesToSettle; update++)
            {
                simulate.FrameUpdate();
            }
        }

        private static VisualElement TheShownCard(VisualElement root)
        {
            List<VisualElement> cards = ShownElements.WithClass(root, StyleNames.Card);
            Assert.That(cards.Count, Is.EqualTo(1), "the end cards shown");
            return cards[0];
        }

        private static List<string> ShownButtonTexts(VisualElement root)
        {
            var texts = new List<string>();
            foreach (Button button in ShownElements.OfType<Button>(root))
            {
                texts.Add(button.text);
            }

            return texts;
        }

        private static List<string> ShownTexts(VisualElement root, string className)
        {
            var texts = new List<string>();
            foreach (Label label in ShownElements.OfType<Label>(root))
            {
                if (label.ClassListContains(className))
                {
                    texts.Add(label.text);
                }
            }

            return texts;
        }
    }
}
