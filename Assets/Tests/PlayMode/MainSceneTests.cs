using System.Collections;
using System.Collections.Generic;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.PlayMode
{
    /// <summary>
    /// The Main scene in Play mode (design section 10.3; P12; Covered Lot v2's screens): it loads by name, as Main is
    /// the one scene in the build, and once it has loaded and run a frame, the Game object's UIDocument is attached to
    /// a panel, which it is only with its panel settings. Without a save it shows the first launch's code screen alone,
    /// titled "COVERED LOT"; with the owner's save of form A and an answer on the play data kept, it shows their home
    /// screen alone (Q179), at form A's first level, with the LEVELS plate only the owner's home has
    /// (PlayScreenInMainTests presses it); with a tester's save and an answer kept, the home screen alone, at the
    /// save's next level, with no LEVELS plate; with a save and no answer kept, the consent screen over the home
    /// screen, with its two answers (P12 item 8). Its panel has the units that the window calls for, which the document keeps
    /// when it is disabled and enabled again. Each test points GameRoot's save at a folder of its own, so no test
    /// touches a save of the editor's own play. The scene loads inside [HostileCulture], so GameRoot runs under the
    /// test culture as well.
    /// </summary>
    [HostileCulture]
    public sealed class MainSceneTests
    {
        private const string MainScene = "Main";
        private const string GameObjectName = "Game";

        private static readonly string[] Title = { "COVERED", "LOT" };

        private string _saveFolder = string.Empty;

        [SetUp]
        public void PointTheSaveAtAFolderOfItsOwn()
        {
            _saveFolder = Path.Combine(Path.GetTempPath(), "covered-lot-playmode-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_saveFolder);
            GameRoot.SaveFolderForTests = _saveFolder;
        }

        [TearDown]
        public void PutTheSaveBack()
        {
            GameRoot.SaveFolderForTests = null;
            if (Directory.Exists(_saveFolder))
            {
                Directory.Delete(_saveFolder, recursive: true);
            }
        }

        [UnityTest]
        public IEnumerator Without_a_save_the_game_shows_the_code_screen_alone()
        {
            yield return LoadMain();

            VisualElement root = ShownRoot();
            List<VisualElement> screens = ShownElements.WithClass(root, StyleNames.FirstLaunch);

            Assert.That(screens.Count, Is.EqualTo(1), "the code screens shown");
            Assert.That(LabelsOf(screens[0], StyleNames.CodeTitle), Is.EqualTo(Title), "the code screen's title");
            Assert.That(ShownElements.WithClass(screens[0], StyleNames.CodeField).Count, Is.EqualTo(1), "the code fields shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.LevelList), Is.Empty, "the level lists shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Play), Is.Empty, "the play screens shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Problems), Is.Empty, "the problem screens shown");
        }

        [UnityTest]
        public IEnumerator With_the_owner_s_save_of_form_A_the_game_shows_their_home_screen_alone_with_the_LEVELS_plate()
        {
            // Written as the save's text, as the PlayMode tests reference no engine DLL (ITestSaves' Read gives an Option).
            File.WriteAllText(Path.Combine(_saveFolder, FileTestSaves.FileName), TestSaveText.Write(TestSave.Start(new TestPlayer.Owner(TestForm.A))));
            KeepAnAnswer();
            yield return LoadMain();

            VisualElement root = ShownRoot();
            List<VisualElement> homes = ShownElements.WithClass(root, StyleNames.Home);

            Assert.That(homes.Count, Is.EqualTo(1), "the home screens shown");
            Assert.That(LabelsOf(homes[0], StyleNames.LevelsHead), Is.EqualTo(new[] { "LEVELS", "LEVEL 1 OF 91" }), "the home screen's levels head: form A's first level, none won");
            Assert.That(ShownElements.WithClass(homes[0], StyleNames.HomeLevels).Count, Is.EqualTo(1), "the LEVELS plates shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.LevelList), Is.Empty, "the level lists shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.FirstLaunch), Is.Empty, "the code screens shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Play), Is.Empty, "the play screens shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Problems), Is.Empty, "the problem screens shown");
        }

        [UnityTest]
        public IEnumerator With_a_tester_s_save_the_game_shows_the_home_screen_alone()
        {
            // K7Q2MU is a tester's code that picks form B.
            File.WriteAllText(Path.Combine(_saveFolder, FileTestSaves.FileName), "covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 3\n");
            KeepAnAnswer();
            yield return LoadMain();

            VisualElement root = ShownRoot();
            List<VisualElement> homes = ShownElements.WithClass(root, StyleNames.Home);

            Assert.That(homes.Count, Is.EqualTo(1), "the home screens shown");
            Assert.That(LabelsOf(homes[0], StyleNames.LevelsHead), Is.EqualTo(new[] { "LEVELS", "LEVEL 3 OF 91" }), "the home screen's levels head");
            Assert.That(ShownElements.WithClass(homes[0], StyleNames.PlayButton).Count, Is.EqualTo(1), "the PLAY plates shown");
            Assert.That(ShownElements.WithClass(homes[0], StyleNames.HomeLevels), Is.Empty, "the LEVELS plates shown, which only the owner's home has");
            Assert.That(ShownElements.WithClass(root, StyleNames.LevelList), Is.Empty, "the level lists shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.FirstLaunch), Is.Empty, "the code screens shown");
        }

        [UnityTest]
        public IEnumerator With_a_save_and_no_answer_kept_the_consent_screen_covers_the_home_screen()
        {
            File.WriteAllText(Path.Combine(_saveFolder, FileTestSaves.FileName), TestSaveText.Write(TestSave.Start(new TestPlayer.Owner(TestForm.A))));
            yield return LoadMain();

            VisualElement root = ShownRoot();

            Assert.That(ShownElements.WithClass(root, StyleNames.PlayData).Count, Is.EqualTo(1), "the play data's screens shown");
            Assert.That(LabelsOf(root, StyleNames.RulesTitle), Is.EqualTo(new[] { "PLAY DATA" }), "the shown screen's heading");
            Assert.That(ShownElements.WithClass(root, StyleNames.Choice).Count, Is.EqualTo(2), "the answers shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Home), Is.Empty, "the home screens shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.LevelList), Is.Empty, "the level lists shown");
        }

        [UnityTest]
        public IEnumerator The_panel_has_the_units_that_its_window_calls_for()
        {
            var window = new PixelSize(new HorizontalPixels(Screen.width), new VerticalPixels(Screen.height));
            PanelSize units = PanelScale.For(window, new PixelRect(new HorizontalPixels(0), new VerticalPixels(0), window)).PanelOf(window);
            yield return LoadMain();

            Vector2 loaded = ShownRoot().panel.visualTree.layout.size;
            UIDocument document = GameObject.Find(GameObjectName).GetComponent<UIDocument>();
            document.enabled = false;
            yield return null;
            document.enabled = true;
            yield return null;
            Vector2 enabledAgain = ShownRoot().panel.visualTree.layout.size;

            Assert.That(loaded.x, Is.EqualTo(units.Width.Value).Within(1f), "the panel's width");
            Assert.That(loaded.y, Is.EqualTo(units.Height.Value).Within(1f), "the panel's height");
            Assert.That(enabledAgain, Is.EqualTo(loaded), "its size once the document was enabled again");
        }

        /// <summary>
        /// Keeps the answer "Play without sending" beside the save, as the consent screen keeps it, written as its text (the
        /// PlayMode tests reference no engine DLL), so the screens start past the consent screen.
        /// </summary>
        private void KeepAnAnswer() =>
            File.WriteAllText(Path.Combine(_saveFolder, PlayDataKeeper.ConsentFileName), "covered-lot-greybox-consent 1\nnot-sending greybox-1 1796000000\n");

        private static IEnumerator LoadMain()
        {
            yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
            yield return null;
        }

        /// <summary>The Game object's document root, which must be on a panel.</summary>
        private static VisualElement ShownRoot()
        {
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(MainScene), "the active scene");
            GameObject? game = GameObject.Find(GameObjectName);
            if (game == null)
            {
                throw new AssertionException("The " + MainScene + " scene holds no active object named " + GameObjectName + ".");
            }

            UIDocument? document = game.GetComponent<UIDocument>();
            if (document == null)
            {
                throw new AssertionException("The " + GameObjectName + " object has no UIDocument.");
            }

            VisualElement root = document.rootVisualElement;
            Assert.That(root.panel, Is.Not.Null, "the panel of the document's root, which only its panel settings give it");
            return root;
        }

        /// <summary>The texts of the shown labels with the class under the root, in the tree's order.</summary>
        private static List<string> LabelsOf(VisualElement root, string className)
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
