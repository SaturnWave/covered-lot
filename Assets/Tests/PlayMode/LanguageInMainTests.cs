using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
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
    /// The language chosen in the game itself (Q117): the Main scene over a save of the test's own, in a build that holds every
    /// language's words (<see cref="LanguageSamples"/>). The choice makes the screens anew in the language, with the languages'
    /// page open as it was, and the game speaks it again at its next start.
    /// </summary>
    [HostileCulture]
    public sealed class LanguageInMainTests
    {
        private const string MainScene = "Main";
        private const string GameObjectName = "Game";

        /// <summary>The folder of the test's own save, while a test runs.</summary>
        private string _saveFolder = string.Empty;

        [UnitySetUp]
        public IEnumerator LoadMainWithEveryLanguage()
        {
            _saveFolder = Path.Combine(Path.GetTempPath(), "covered-lot-playmode-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_saveFolder);
            File.WriteAllText(Path.Combine(_saveFolder, FileTestSaves.FileName), TestSaveText.Write(TestSave.Start(new TestPlayer.Owner(TestForm.A))));
            File.WriteAllText(Path.Combine(_saveFolder, PlayDataKeeper.ConsentFileName), "covered-lot-greybox-consent 1\nnot-sending greybox-1 1796000000\n");
            GameRoot.SaveFolderForTests = _saveFolder;
            GameRoot.WordsForTests = LanguageSamples.Words;
            yield return StartTheGame();
        }

        [UnityTearDown]
        public IEnumerator PutTheSaveBack()
        {
            GameRoot.SaveFolderForTests = null;
            GameRoot.WordsForTests = null;
            Copy.Speak(EnglishWords.Instance);
            if (Directory.Exists(_saveFolder))
            {
                Directory.Delete(_saveFolder, recursive: true);
            }

            yield break;
        }

        [UnityTest]
        public IEnumerator A_choice_makes_the_screens_anew_in_the_language_and_the_next_start_speaks_it()
        {
            ScreenHost english = Host();
            english.ShowLanguages();
            english.Languages.ScriptChoose(Language.German);
            yield return null;
            yield return null;

            ScreenHost german = Host();
            bool showsThePage = Shows(german, StyleNames.Languages);
            string title = Title(german.Languages);
            german.Back();
            german.Back();
            yield return null;
            List<string> home = ShownElements.LabelTexts(german.Home);
            yield return StartTheGame();

            Assert.That(german, Is.Not.SameAs(english), "whether the screens are new ones");
            Assert.That(english.panel, Is.Null, "whether the old ones have left the document");
            Assert.That(showsThePage, Is.True, "whether the languages' page is open in them");
            Assert.That(title, Is.EqualTo(Longer("LANGUAGE")), "the page's title");
            Assert.That(home, Does.Contain(Longer("PLAY")), "the home behind it");
            Assert.That(ShownElements.LabelTexts(Host().Home), Does.Contain(Longer("PLAY")), "the home at the next start");
        }

        private static string Longer(string english) => LongerWords.Instance.TextOf(string.Empty, english);

        private static IEnumerator StartTheGame()
        {
            yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
            yield return null;
        }

        private static ScreenHost Host() => GameObject.Find(GameObjectName).GetComponent<UIDocument>().rootVisualElement.Q<ScreenHost>();

        private static bool Shows(VisualElement within, string className) => ShownElements.WithClass(within, className).Any();

        private static string Title(VisualElement page) => ShownElements.WithClass(page, StyleNames.RulesTitle).OfType<Label>().Single().text;
    }
}
