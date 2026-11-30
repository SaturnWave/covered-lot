using System.Collections.Generic;
using System.IO;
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
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The first launch in Unity's UI (P12): without a save the screens show the code screen, a code that is not one
    /// brings the wrong-code line and keeps the screen, and a tester's code keeps the save and shows the code's form's
    /// level list. The save file (FileTestSaves) writes and reads back a save, replaces it, and gives none for a missing
    /// file or one that does not read. The owner's code is a test's own, as the game's is kept off the repository.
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

        private string _folder = string.Empty;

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
        public void A_tester_s_code_keeps_the_save_and_shows_the_code_s_form_s_level_list()
        {
            var saves = new MemorySaves();
            ScreenHost host = Show(saves);

            host.FirstLaunch.Code.value = "k7q2-mu";
            ClickStart(host);

            Assert.That(ShownElements.WithClass(host, StyleNames.FirstLaunch), Is.Empty, "the code screens shown after the code");
            List<VisualElement> lists = ShownElements.WithClass(host, StyleNames.LevelList);
            Assert.That(lists.Count, Is.EqualTo(1), "the level lists shown");
            Assert.That(ShownElements.WithClass(lists[0], StyleNames.LevelButton).Count, Is.EqualTo(92), "form B's entries: the Example and its 91 levels");
            Assert.That(saves.Written.Count, Is.EqualTo(1), "the saves written");
            Assert.That(TestSaveText.Write(saves.Written[0]), Is.EqualTo("covered-lot-greybox-save 1\ntester " + FormBCode + "\nnext 1\n"), "the save");
        }

        [Test]
        public void The_save_file_writes_reads_back_and_replaces_a_save()
        {
            var file = new FileTestSaves(_folder);
            TestSave first = TestSave.Start(new TestPlayer.Owner(TestForm.B));
            var second = new TestSave(new TestPlayer.Owner(TestForm.A), new LevelNumber(7));

            Assert.That(file.Read().HasValue, Is.False, "a save before any is written");
            file.Write(first);
            Assert.That(file.Read(), Is.EqualTo(Option.Some(first)), "the save read back");
            file.Write(second);

            Assert.That(file.Read(), Is.EqualTo(Option.Some(second)), "the save read back after another");
            Assert.That(File.ReadAllText(Path.Combine(_folder, FileTestSaves.FileName)), Is.EqualTo(TestSaveText.Write(second)), "the file's text");
            Assert.That(Directory.GetFiles(_folder).Length, Is.EqualTo(1), "the files in the folder: the save alone");
        }

        [Test]
        public void A_save_file_that_does_not_read_gives_no_save()
        {
            File.WriteAllText(Path.Combine(_folder, FileTestSaves.FileName), "not a save");

            Assert.That(new FileTestSaves(_folder).Read().HasValue, Is.False, "the save of a file that does not read");
        }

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

        /// <summary>A save kept in memory, with every save written in order.</summary>
        private sealed class MemorySaves : ITestSaves
        {
            private Option<TestSave> _kept;

            public List<TestSave> Written { get; } = new List<TestSave>();

            public Option<TestSave> Read() => _kept;

            public void Write(TestSave save)
            {
                Written.Add(save);
                _kept = Option.Some(save);
            }
        }
    }
}
