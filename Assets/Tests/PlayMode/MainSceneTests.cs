using System.Collections;
using System.Collections.Generic;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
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
    /// The Main scene in Play mode (design section 10.3; P12): it loads by name, as Main is the one scene in the build, and
    /// once it has loaded and run a frame, the Game object's UIDocument is attached to a panel, which it is only with its
    /// panel settings. Without a save it shows the first launch's code screen alone; with the owner's save of form A it
    /// shows that form's level list alone, titled with the game's title, with a button for the Example and one for each of
    /// the form's levels, and the form button naming form A; with a tester's save it shows the home screen alone, at the save's next level. Each test points GameRoot's save at a folder of its own, so no test touches a save of the
    /// editor's own play. The scene loads inside [HostileCulture], so GameRoot runs under the test culture as well.
    /// </summary>
    [HostileCulture]
    public sealed class MainSceneTests
    {
        private const string MainScene = "Main";
        private const string GameObjectName = "Game";

        /// <summary>The Example and the levels engine-sync.txt records for form A; a sync that changes the count changes this.</summary>
        private const int FormAEntries = 92;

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
            Assert.That(TitlesOf(screens[0]), Is.EqualTo(new[] { Copy.GameTitle }), "the titles the code screen shows");
            Assert.That(ShownElements.WithClass(screens[0], StyleNames.CodeField).Count, Is.EqualTo(1), "the code fields shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.LevelList), Is.Empty, "the level lists shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Play), Is.Empty, "the play screens shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Problems), Is.Empty, "the problem screens shown");
        }

        [UnityTest]
        public IEnumerator With_the_owner_s_save_of_form_A_the_game_shows_its_level_list_alone()
        {
            // Written as the save's text, as the PlayMode tests reference no engine DLL (ITestSaves' Read gives an Option).
            File.WriteAllText(Path.Combine(_saveFolder, FileTestSaves.FileName), TestSaveText.Write(TestSave.Start(new TestPlayer.Owner(TestForm.A))));
            yield return LoadMain();

            VisualElement root = ShownRoot();
            List<VisualElement> lists = ShownElements.WithClass(root, StyleNames.LevelList);

            Assert.That(lists.Count, Is.EqualTo(1), "the level lists shown");
            Assert.That(TitlesOf(lists[0]), Is.EqualTo(new[] { Copy.GameTitle }), "the titles the level list shows");
            Assert.That(ShownElements.WithClass(lists[0], StyleNames.LevelButton).Count, Is.EqualTo(FormAEntries), "the entries' buttons the level list shows");
            Assert.That(ShownElements.ButtonTexts(root), Does.Contain(Copy.FormButton(TestForm.A)), "the buttons shown, which name the save's form");
            Assert.That(ShownElements.WithClass(root, StyleNames.FirstLaunch), Is.Empty, "the code screens shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Play), Is.Empty, "the play screens shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.Problems), Is.Empty, "the problem screens shown");
        }

        [UnityTest]
        public IEnumerator With_a_tester_s_save_the_game_shows_the_home_screen_alone()
        {
            // K7Q2MU is a tester's code that picks form B.
            File.WriteAllText(Path.Combine(_saveFolder, FileTestSaves.FileName), "covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 3\n");
            yield return LoadMain();

            VisualElement root = ShownRoot();
            List<VisualElement> homes = ShownElements.WithClass(root, StyleNames.Home);

            Assert.That(homes.Count, Is.EqualTo(1), "the home screens shown");
            Assert.That(ShownElements.WithClass(homes[0], StyleNames.Message).Count, Is.EqualTo(1), "the home screen's lines");
            Assert.That(((Label)ShownElements.WithClass(homes[0], StyleNames.Message)[0]).text, Is.EqualTo("Level 3 of 91"), "the home screen's line");
            Assert.That(ShownElements.WithClass(root, StyleNames.LevelList), Is.Empty, "the level lists shown");
            Assert.That(ShownElements.WithClass(root, StyleNames.FirstLaunch), Is.Empty, "the code screens shown");
        }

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

        private static List<string> TitlesOf(VisualElement screen)
        {
            var titles = new List<string>();
            foreach (VisualElement title in ShownElements.WithClass(screen, StyleNames.Title))
            {
                titles.Add(title is Label label ? label.text : title.GetType().Name);
            }

            return titles;
        }
    }
}
