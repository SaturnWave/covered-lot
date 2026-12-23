using System.IO;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// A release build's start in Play's closed test (Q200): a new install leaves the code screen for its form's home with
    /// a tester code the game made, keeps it as the install's save, and answers the consent with "Play without sending";
    /// an install that has a save and an answer keeps both.
    /// </summary>
    [HostileCulture]
    public sealed class ClosedTestStartTests
    {
        private const string Version = "0.1.0";

        private string _folder = string.Empty;

        [SetUp]
        public void MakeAFolderOfItsOwn()
        {
            _folder = Path.Combine(Path.GetTempPath(), "covered-lot-closed-test-" + System.Guid.NewGuid().ToString("N"));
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
        public void A_new_install_gets_a_made_tester_code_its_forms_home_and_play_without_sending()
        {
            Navigator navigator = Navigator();
            PlayDataKeeper playData = PlayDataKeeper.Open(_folder, Version);
            Assume.That(navigator.Screen, Is.InstanceOf<AppScreen.FirstLaunch>(), "the screen of a new install");

            ClosedTestStart.Settle(navigator, playData);

            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Home>(), "the screen after the start");
            Assert.That(new FileTestSaves(_folder).Read().TryGet(out TestSave? save), Is.True, "whether the save was kept");
            Assert.That(save!.Player, Is.InstanceOf<TestPlayer.Tester>(), "who plays");
            Assert.That(playData.Consent.TryGet(out PlayDataConsent? consent), Is.True, "whether the consent is answered");
            Assert.That(consent, Is.InstanceOf<PlayDataConsent.NotSending>(), "the answer");
            Assert.That(File.Exists(Path.Combine(_folder, PlayDataKeeper.ConsentFileName)), Is.True, "whether the answer's file was kept");
        }

        [Test]
        public void An_install_with_a_save_and_an_answer_keeps_them()
        {
            Assume.That(TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code), Is.True, "the test's code");
            var player = new TestPlayer.Tester(code!);
            new FileTestSaves(_folder).Write(TestSave.Start(player));
            PlayDataKeeper.Open(_folder, Version).SendMyPlayData();
            Navigator navigator = Navigator();
            PlayDataKeeper playData = PlayDataKeeper.Open(_folder, Version);

            ClosedTestStart.Settle(navigator, playData);

            Assert.That(navigator.Screen, Is.InstanceOf<AppScreen.Home>(), "the screen after the start");
            Assert.That(new FileTestSaves(_folder).Read().TryGet(out TestSave? save), Is.True, "whether the save is still there");
            Assert.That(save!.Player, Is.EqualTo(player), "who plays");
            Assert.That(playData.Consent.TryGet(out PlayDataConsent? consent), Is.True, "whether the consent is answered");
            Assert.That(consent, Is.InstanceOf<PlayDataConsent.Sending>(), "the answer");
        }

        private Navigator Navigator() =>
            new Navigator(new FileTestSaves(_folder), form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), OwnerCode.Shipped);
    }
}
