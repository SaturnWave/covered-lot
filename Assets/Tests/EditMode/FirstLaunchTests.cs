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
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The first launch in the user's design (Covered Lot v2: the code ticket): without a save the screens show the
    /// code screen, whose six cells show the code as it is typed, past six the last six; a code that is not one brings
    /// the wrong-code line, which an edit takes away, and keeps the screen; a tester's code keeps the save and shows
    /// the home screen at the first level of the code's form; and the owner's code keeps theirs and shows their home
    /// screen, whose LEVELS plate shows the level list (Q179). Every motion plays out before a test reads the screen.
    /// The save file (FileTestSaves) writes and reads back a save in UTF-8 without a byte-order mark, replaces it, and
    /// gives none for a missing file; a file that does not read gives none and a warning, and a file that cannot be
    /// read or written is logged as an error. The owner's code is a test's own, as the game's is kept off the
    /// repository.
    /// </summary>
    [HostileCulture]
    public sealed class FirstLaunchTests : UITestFixture
    {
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

            Assert.That(Shows(host, StyleNames.FirstLaunch), Is.True, "whether the code screen shows");
            Assert.That(Texts(host.FirstLaunch, StyleNames.CodeTitle), Is.EqualTo(new[] { "COVERED", "LOT" }), "the code screen's title");
            Assert.That(Shows(host.FirstLaunch, StyleNames.CodeError), Is.False, "whether the wrong-code line shows before a code");

            host.FirstLaunch.Code.value = "K7Q2MV";
            Click(simulate, host, host.FirstLaunch, StyleNames.PlayButton);

            Assert.That(Shows(host, StyleNames.FirstLaunch), Is.True, "whether the code screen shows after a wrong code");
            Assert.That(Texts(host.FirstLaunch, StyleNames.CodeError), Is.EqualTo(new[] { Copy.NotATesterCode }), "the wrong-code line after a wrong code");
            Assert.That(saves.Written, Is.Empty, "the saves written");
        }

        [Test]
        public void The_code_s_cells_show_what_is_typed_in_capitals_without_its_dash()
        {
            ScreenHost host = Show(new MemorySaves());

            host.FirstLaunch.Code.value = "k7-q2";
            Settle(simulate, host);

            Assert.That(Texts(host.FirstLaunch, StyleNames.CodeCell), Is.EqualTo(new[] { "K", "7", "Q", "2", string.Empty, string.Empty }), "the code's cells");
            Assert.That(Texts(host.FirstLaunch, StyleNames.ButtonLabel), Is.EqualTo(new[] { "START" }), "the code screen's plates");
        }

        /// <summary>
        /// A key pressed twice: the seventh character shows, as the cells move on to the last six, and START finds no code;
        /// the first Backspace brings the six back, which START takes. The field keeps room for the owner's longer code.
        /// </summary>
        [Test]
        public void A_seventh_character_shows_in_the_cells_and_the_first_Backspace_takes_it_off()
        {
            var saves = new MemorySaves();
            ScreenHost host = Show(saves);

            host.FirstLaunch.Code.value = "K7Q2MUU";
            Settle(simulate, host);
            List<string> seven = Texts(host.FirstLaunch, StyleNames.CodeCell);
            Click(simulate, host, host.FirstLaunch, StyleNames.PlayButton);
            bool wrong = Shows(host.FirstLaunch, StyleNames.CodeError);
            host.FirstLaunch.Code.value = "K7Q2MU";
            Settle(simulate, host);
            List<string> six = Texts(host.FirstLaunch, StyleNames.CodeCell);
            Click(simulate, host, host.FirstLaunch, StyleNames.PlayButton);

            Assert.That(seven, Is.EqualTo(new[] { "7", "Q", "2", "M", "U", "U" }), "the cells with seven characters typed: the last six");
            Assert.That(wrong, Is.True, "whether START with seven characters shows the wrong-code line");
            Assert.That(six, Is.EqualTo(new[] { "K", "7", "Q", "2", "M", "U" }), "the cells after the first Backspace");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether START with the six shows the home screen");
            Assert.That(saves.Written.Count, Is.EqualTo(1), "the saves written");
            Assert.That(host.FirstLaunch.Code.maxLength, Is.GreaterThanOrEqualTo(16), "the characters the field takes: room for the owner's code");
        }

        [Test]
        public void An_edit_after_a_wrong_code_takes_the_wrong_code_line_away()
        {
            ScreenHost host = Show(new MemorySaves());
            host.FirstLaunch.Code.value = "K7Q2MV";
            Click(simulate, host, host.FirstLaunch, StyleNames.PlayButton);
            bool shown = Shows(host.FirstLaunch, StyleNames.CodeError);

            host.FirstLaunch.Code.value = "K7Q2M";
            Settle(simulate, host);

            Assert.That(shown, Is.True, "the premise: whether the wrong-code line showed after START");
            Assert.That(Shows(host.FirstLaunch, StyleNames.CodeError), Is.False, "whether the wrong-code line shows after an edit");
        }

        [Test]
        public void A_tester_s_code_keeps_the_save_and_shows_the_home_screen_at_the_first_level_of_the_code_s_form()
        {
            var saves = new MemorySaves();
            ScreenHost host = Show(saves);

            host.FirstLaunch.Code.value = "k7q2-mu";
            Click(simulate, host, host.FirstLaunch, StyleNames.PlayButton);

            Assert.That(Shows(host, StyleNames.FirstLaunch), Is.False, "whether the code screen shows after the code");
            Assert.That(Shows(host, StyleNames.LevelList), Is.False, "whether a level list shows, which a tester has none of");
            Assert.That(Shows(host, StyleNames.Home), Is.True, "whether the home screen shows");
            Assert.That(Texts(host.Home, StyleNames.LevelsHead), Is.EqualTo(new[] { "LEVELS", "LEVEL 1 OF 91" }), "the home screen's levels head: form B's 91 levels");
            Assert.That(saves.Written.Count, Is.EqualTo(1), "the saves written");
            Assert.That(
                TestSaveText.Write(saves.Written[0]),
                Is.EqualTo("covered-lot-greybox-save 5\ntester " + FormBCode + "\npack greybox-jam-1-b\nnext 1\ngold 0\nfirst-game in-progress\nfree-spares 0\nstars 0\nslide-by drag\nmotion-speed 100\nmotion phone\nsound on\nmusic on\n"),
                "the save: no gold yet, the first game not played, no free spare had, no level won, the default settings");
        }

        [Test]
        public void The_owner_s_code_keeps_the_save_and_shows_the_home_screen_whose_LEVELS_plate_shows_the_level_list()
        {
            var saves = new MemorySaves();
            ScreenHost host = Show(saves);

            host.FirstLaunch.Code.value = "testowner2345678";
            Click(simulate, host, host.FirstLaunch, StyleNames.PlayButton);
            bool codeScreen = Shows(host, StyleNames.FirstLaunch);
            bool home = Shows(host, StyleNames.Home);
            List<string> head = Texts(host.Home, StyleNames.LevelsHead);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);

            Assert.That(codeScreen, Is.False, "whether the code screen shows after the owner's code");
            Assert.That(home, Is.True, "whether the home screen shows after the owner's code");
            Assert.That(head, Is.EqualTo(new[] { "LEVELS", "LEVEL 1 OF 91" }), "the home screen's levels head: form A's 91 levels, none won");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether LEVELS shows the level list");
            Assert.That(saves.Written.Count, Is.EqualTo(1), "the saves written");
            Assert.That(
                TestSaveText.Write(saves.Written[0]),
                Is.EqualTo("covered-lot-greybox-save 5\nowner A\npack greybox-jam-1-a\nnext 1\ngold 0\nfirst-game in-progress\nfree-spares 0\nstars 0\nslide-by drag\nmotion-speed 100\nmotion phone\nsound on\nmusic on\n"),
                "the owner's save: form A, as a tester's starts");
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
            Settle(simulate, host);
            return host;
        }
    }
}
