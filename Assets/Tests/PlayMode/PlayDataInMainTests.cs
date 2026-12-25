using System.Collections;
using System.IO;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoveredLot.Tests.PlayMode
{
    /// <summary>
    /// The play data in the Main scene (P12 item 8): GameRoot opens it beside the save, in the folder each test points it
    /// at. With the owner's save and the choice to send kept there, the launch begins the log, whose outbox file holds the
    /// session's start under the owner's id, and going to the background (OnApplicationPause) sends the batch to the sink
    /// tied to no destination, which keeps it in the play-data folder under the batch's key. An exception in Unity's log goes
    /// into the outbox by its type, without its words. Without the choice, only the game-session counts are kept. The files are
    /// read as text, as the PlayMode tests reference no engine DLL.
    /// </summary>
    [HostileCulture]
    public sealed class PlayDataInMainTests
    {
        private const string MainScene = "Main";
        private const string GameObjectName = "Game";

        private string _saveFolder = string.Empty;

        [SetUp]
        public void PointTheSaveAtAFolderOfItsOwn()
        {
            _saveFolder = Path.Combine(Path.GetTempPath(), "covered-lot-playmode-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_saveFolder);
            GameRoot.SaveFolderForTests = _saveFolder;
            File.WriteAllText(Path.Combine(_saveFolder, FileTestSaves.FileName), TestSaveText.Write(TestSave.Start(new TestPlayer.Owner(TestForm.A))));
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

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator A_launch_by_a_player_who_sends_logs_the_session_and_going_to_the_background_sends_it()
        {
            File.WriteAllText(Path.Combine(_saveFolder, PlayDataKeeper.ConsentFileName), "covered-lot-greybox-consent 1\nsending greybox-1 1796000000\n");
            yield return LoadMain();

            string outbox = File.ReadAllText(Path.Combine(_saveFolder, PlayDataKeeper.OutboxFileName));
            Game().SendMessage("OnApplicationPause", true);
            string[] sent = Directory.GetFiles(Path.Combine(_saveFolder, PlayDataKeeper.SinkFolderName));
            Game().SendMessage("OnApplicationPause", false);

            Assert.That(outbox, Does.Contain("\"session_start\""), "the outbox's file after the launch");
            Assert.That(outbox, Does.Contain("\"tester\":\"owner\""), "the tester the outbox's batch is sent under");
            Assert.That(sent.Select(Path.GetFileName).ToArray(), Has.Length.EqualTo(1).And.All.StartWith("owner-1-"), "the batches the sink keeps");
            Assert.That(File.ReadAllText(sent[0]), Does.Contain("\"session_start\""), "the batch the sink keeps");
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator An_exception_that_nothing_caught_goes_into_the_outbox_without_its_words()
        {
            File.WriteAllText(Path.Combine(_saveFolder, PlayDataKeeper.ConsentFileName), "covered-lot-greybox-consent 1\nsending greybox-1 1796000000\n");
            yield return LoadMain();

            UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, "InvalidOperationException: The words of the exception");
            Debug.LogException(new System.InvalidOperationException("The words of the exception"));
            yield return null;
            yield return null;

            string outbox = File.ReadAllText(Path.Combine(_saveFolder, PlayDataKeeper.OutboxFileName));
            Assert.That(outbox, Does.Contain("\"error_type\":\"InvalidOperationException\""), "the type of the exception in the outbox's file");
            Assert.That(outbox, Does.Not.Contain("The words"), "the outbox's file");
        }

        [UnityEngine.TestTools.UnityTest]
        public IEnumerator A_launch_by_a_player_who_has_not_chosen_keeps_only_the_counts()
        {
            yield return LoadMain();
            Game().SendMessage("OnApplicationPause", true);
            Game().SendMessage("OnApplicationPause", false);

            string[] files = Directory.GetFileSystemEntries(_saveFolder).Select(Path.GetFileName).OrderBy(name => name, System.StringComparer.Ordinal).ToArray();

            Assert.That(files, Is.EqualTo(new[] { PlayDataKeeper.CountersFileName, FileTestSaves.FileName }), "the files and folders beside the save");
        }

        private static IEnumerator LoadMain()
        {
            yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
            yield return null;
        }

        private static GameObject Game()
        {
            GameObject? game = GameObject.Find(GameObjectName);
            return game != null ? game : throw new AssertionException("The " + MainScene + " scene holds no active object named " + GameObjectName + ".");
        }
    }
}
