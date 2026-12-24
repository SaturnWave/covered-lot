using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Pictures;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.PlayMode
{
    /// <summary>
    /// The trial build in the Main scene (U32): it opens on the campaign's home at Level 1 at once, with no code to type and
    /// nothing asked, and shows nothing of the owner's; and once its player is past Level 20 the game has all it has to open.
    /// The release build beside it, over the same save, has the levels alone.
    /// </summary>
    [HostileCulture]
    public sealed class TrialInMainTests
    {
        private const string MainScene = "Main";
        private const string GameObjectName = "Game";

        /// <summary>The folder of the test's own save, while a test runs.</summary>
        private string _saveFolder = string.Empty;

        [SetUp]
        public void PointTheSaveAtAFolderOfItsOwn()
        {
            _saveFolder = Path.Combine(Path.GetTempPath(), "covered-lot-playmode-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_saveFolder);
            GameRoot.SaveFolderForTests = _saveFolder;
            GameRoot.BuildForTests = BuildKind.Trial;
        }

        [TearDown]
        public void PutTheSaveAndTheBuildBack()
        {
            GameRoot.SaveFolderForTests = null;
            GameRoot.BuildForTests = null;
            if (Directory.Exists(_saveFolder))
            {
                Directory.Delete(_saveFolder, recursive: true);
            }
        }

        [UnityTest]
        public IEnumerator It_opens_on_the_home_at_Level_1_with_nothing_to_type_or_to_answer_and_nothing_of_the_owner_s()
        {
            yield return StartTheGame();

            ScreenHost host = Host();
            Assert.That(ShownElements.LabelTexts(host.Home), Does.Contain("LEVEL 1 OF 1083"), "the home's words");
            foreach (string others in new[] { StyleNames.FirstLaunch, StyleNames.PlayData, StyleNames.HomeLevels, StyleNames.HomeTicket, StyleNames.DevLine })
            {
                Assert.That(ShownElements.WithClass(host, others), Is.Empty, "what shows of " + others);
            }
        }

        [UnityTest]
        public IEnumerator Past_Level_20_it_has_all_the_game_has_where_a_release_build_has_the_levels_alone()
        {
            KeepAPlayerAtLevel35();
            yield return StartTheGame();
            ScreenHost trial = Host();
            List<string> home = ShownElements.LabelTexts(trial.Home);
            int tickets = ShownElements.WithClass(trial.Home, StyleNames.HomeTicket).Count;
            bool hasGoldAndLives = Shows(trial.Home, StyleNames.HomeGold) && Shows(trial.Home, StyleNames.Lives);
            ShownElements.WithClass(trial.Home, StyleNames.HomeSettings).OfType<PlateButton>().Single().ScriptPress();
            yield return null;
            bool hasStats = Shows(trial, StyleNames.SettingsStats);

            GameRoot.BuildForTests = BuildKind.Release;
            yield return StartTheGame();
            ScreenHost release = Host();

            Assert.That(home, Does.Contain("LEVEL 35 OF 1083"), "the home's words");
            Assert.That((tickets, hasGoldAndLives, hasStats), Is.EqualTo((2, true, true)), "the Daily Lot's ticket and the duels', the gold and the lives, and the stats");
            Assert.That(ShownElements.LabelTexts(release.Home), Does.Contain("LEVEL 35 OF 1083"), "the words of the release build's home");
            Assert.That(Shows(release, StyleNames.HomeTicket) || Shows(release, StyleNames.HomeGold), Is.False, "whether the release build has a ticket or the gold");
        }

        /// <summary>Written as the save's text, as the PlayMode tests reference no engine DLL: the levels before Level 35 are won with one star each.</summary>
        private void KeepAPlayerAtLevel35() => File.WriteAllText(
            Path.Combine(_saveFolder, FileCampaignSave.FileName),
            "{\"firstGameOver\":true,\"format\":\"covered-lot-save\",\"formatVersion\":1,\"freeSpares\":2,\"gold\":415,\"next\":34,\"pack\":\"campaign-jam\",\"packVersion\":1,"
            + "\"settings\":{\"motion\":\"full\",\"music\":true,\"slideBy\":\"drag\",\"sound\":true,\"speed\":100},\"stars\":\"" + new string('1', 34) + "\"}");

        private static IEnumerator StartTheGame()
        {
            yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
            yield return null;
        }

        private static ScreenHost Host() => GameObject.Find(GameObjectName).GetComponent<UIDocument>().rootVisualElement.Q<ScreenHost>();

        private static bool Shows(VisualElement within, string className) => ShownElements.WithClass(within, className).Any();
    }
}
