using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The first launch in Unity's UI (P12): without a save the screens show the code screen, a code that is not one
    /// brings the wrong-code line and keeps the screen, and a tester's code keeps the save and shows the home screen at
    /// the first level of the code's form. The save file (FileTestSaves) writes and reads back a save in UTF-8 without a
    /// byte-order mark, replaces it, and gives none for a missing file; a file that does not read gives none and a warning,
    /// and a file that cannot be read or written is logged as an error. The owner's code is a test's own, as the game's is kept off the repository.
    /// </summary>
    [HostileCulture]
    public sealed class FirstLaunchTests : UITestFixture
    {
        /// <summary>The panel updates a click needs: the repaint's styles, the layout, and the layout a geometry change makes.</summary>
        private const int UpdatesToSettle = 3;

        /// <summary>K is in place 17 of the alphabet, so this code picks form B.</summary>
        private const string FormBCode = "K7Q2MU";

        private static readonly Vector2 PhonePanel = new Vector2(360, 800);

        private static readonly OwnerCode TestOwner = new OwnerCode(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly Encoding Utf8WithoutMark = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        private string _folder = string.Empty;

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanelAndAFolderOfItsOwn()
        {
            panelSize = PhonePanel;
            _folder = Path.Combine(Path.GetTempPath(), "covered-lot-editmode-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void DeleteTheFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [Test]
        public void Without_a_save_the_code_screen_shows_and_a_wrong_code_brings_the_line_asking_again()
        {
            var saves = new MemorySaves();
            ScreenHost host = Show(saves);

            Assert.That(ShownElements.WithClass(host, StyleNames.FirstLaunch).Count, Is.EqualTo(1), "the code screens shown");
            Assert.That(ShownTexts(host), Does.Not.Contain(Copy.NotATesterCode), "the wrong-code line before a code");

            host.FirstLaunch.Code.value = "K7Q2MV";
            ClickStart(host);

            Assert.That(ShownElements.WithClass(host, StyleNames.FirstLaunch).Count, Is.EqualTo(1), "the code screens shown after a wrong code");
            Assert.That(ShownTexts(host), Does.Contain(Copy.NotATesterCode), "the wrong-code line after a wrong code");
            Assert.That(saves.Written, Is.Empty, "the saves written");
        }

        [Test]
        public void A_tester_s_code_keeps_the_save_and_shows_the_home_screen_at_the_first_level_of_the_code_s_form()
        {
            var saves = new MemorySaves();
            ScreenHost host = Show(saves);

            host.FirstLaunch.Code.value = "k7q2-mu";
            ClickStart(host);

            Assert.That(ShownElements.WithClass(host, StyleNames.FirstLaunch), Is.Empty, "the code screens shown after the code");
            Assert.That(ShownElements.WithClass(host, StyleNames.LevelList), Is.Empty, "the level lists shown, which a tester has none of");
            List<VisualElement> homes = ShownElements.WithClass(host, StyleNames.Home);
            Assert.That(homes.Count, Is.EqualTo(1), "the home screens shown");
            Assert.That(ShownElements.LabelTexts(homes[0]), Is.EqualTo(new[] { Copy.GameTitle, "Level 1 of 91" }), "the home screen's lines: form B's 91 levels");
            Assert.That(saves.Written.Count, Is.EqualTo(1), "the saves written");
            Assert.That(TestSaveText.Write(saves.Written[0]), Is.EqualTo("covered-lot-greybox-save 1\ntester " + FormBCode + "\npack greybox-jam-1-b\nnext 1\n"), "the save");
        }

        [Test]
        public void The_save_file_writes_reads_back_and_replaces_a_save()
        {
            var file = new FileTestSaves(_folder);
            TestSave first = TestSave.Start(new TestPlayer.Owner(TestForm.B));
            TestSave second = TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(7));

            Assert.That(file.Read().HasValue, Is.False, "a save before any is written");
            file.Write(first);
            Assert.That(file.Read(), Is.EqualTo(Option.Some(first)), "the save read back");
            file.Write(second);

            Assert.That(file.Read(), Is.EqualTo(Option.Some(second)), "the save read back after another");
            Assert.That(File.ReadAllBytes(SavePath), Is.EqualTo(Utf8WithoutMark.GetBytes(TestSaveText.Write(second))), "the file's bytes: the text in UTF-8, without a byte-order mark");
            Assert.That(Directory.GetFiles(_folder).Length, Is.EqualTo(1), "the files in the folder: the save alone");
        }

        [Test]
        public void A_save_file_that_does_not_read_gives_no_save_and_a_warning()
        {
            File.WriteAllText(SavePath, "not a save");

            LogAssert.Expect(LogType.Warning, new Regex("does not read as a save"));
            Assert.That(new FileTestSaves(_folder).Read().HasValue, Is.False, "the save of a file that does not read");
        }

        [Test]
        public void A_save_file_that_cannot_be_read_gives_no_save_and_an_error()
        {
            File.WriteAllText(SavePath, TestSaveText.Write(TestSave.Start(new TestPlayer.Owner(TestForm.A))));

            LogAssert.Expect(LogType.Error, new Regex("could not be read"));
            using (new FileStream(SavePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.That(new FileTestSaves(_folder).Read().HasValue, Is.False, "the save of a file held shut by another stream");
            }
        }

        [Test]
        public void A_save_that_cannot_be_written_is_logged_as_an_error_and_the_game_goes_on()
        {
            string missing = Path.Combine(_folder, "missing");

            LogAssert.Expect(LogType.Error, new Regex("could not be written"));
            new FileTestSaves(missing).Write(TestSave.Start(new TestPlayer.Owner(TestForm.A)));

            Assert.That(Directory.Exists(missing), Is.False, "the missing folder, which the write does not make");
        }

        private string SavePath => Path.Combine(_folder, FileTestSaves.FileName);

        private ScreenHost Show(ITestSaves saves)
        {
            var navigator = new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), TestOwner);
            var host = new ScreenHost(navigator, BuildKind.Release);
            rootVisualElement.Add(host);
            Settle();
            return host;
        }

        private void ClickStart(ScreenHost host)
        {
            foreach (Button button in ShownElements.OfType<Button>(host))
            {
                if (button.text == Copy.Start)
                {
                    simulate.Click(button);
                    Settle();
                    return;
                }
            }

            throw new AssertionException("No shown button reads " + Copy.Start + ".");
        }

        private void Settle()
        {
            for (int update = 0; update < UpdatesToSettle; update++)
            {
                simulate.FrameUpdate();
            }
        }

        private static List<string> ShownTexts(VisualElement root)
        {
            var texts = new List<string>();
            foreach (Label label in ShownElements.OfType<Label>(root))
            {
                texts.Add(label.text);
            }

            return texts;
        }
    }
}
