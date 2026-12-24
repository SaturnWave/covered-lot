using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CoveredLot.Client;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleMeta;
using UnityEngine;
using UnityEngine.TestTools;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The start of a release build, the version the store gives everyone (P15 item 9): a new install opens on the campaign's
    /// home at Level 1, with nothing to type and nothing answered in the player's name; an update over the closed test's release
    /// goes on from its save (Q235); what the player changes is there at the next start, their language too; the game has its
    /// levels alone, for now, with the cards that explain their tags; and a save it cannot play on from is put aside, where the
    /// ones put aside before it stay.
    /// </summary>
    [HostileCulture]
    public sealed class StoreStartTests
    {
        private const string Version = "0.2.0";

        private string _folder = string.Empty;

        [SetUp]
        public void MakeAFolderOfItsOwn()
        {
            _folder = Path.Combine(Path.GetTempPath(), "covered-lot-store-start-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void DeleteTheFolderAndSpeakEnglish()
        {
            Copy.Speak(EnglishWords.Instance);
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [Test]
        public void A_new_install_opens_on_the_campaign_s_home_with_nothing_to_type_or_to_answer()
        {
            PlayDataKeeper playData = PlayDataKeeper.Open(_folder, Version);

            AppScreen.Home home = HomeOf(StoreStart.NavigatorIn(_folder, playData, new FailAnalystOnAWorker(), LanguagesOfTheBuild()));

            Assert.That(home.Levels, Is.EqualTo(1083), "the campaign's levels");
            Assert.That(home.Next, Is.EqualTo(Option.Some(new LevelNumber(1))), "the next level");
            Assert.That(playData.Consent.HasValue, Is.False, "whether the game has answered for the player");
            Assert.That(File.Exists(SavePath), Is.False, "whether there is a save before the player has done anything");
        }

        /// <summary>The file as release 0.1.0 wrote it, in its folder, which the update keeps.</summary>
        [Test]
        public void A_player_of_the_closed_test_s_release_goes_on_at_their_level_with_their_gold_and_settings()
        {
            File.WriteAllText(
                Path.Combine(_folder, FileTestSaves.FileName),
                "covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 35\ngold 640\nfirst-game completed\nfree-spares 2\n"
                + "stars 3213\nslide-by tap\nmotion-speed 80\nmotion full\n");

            Navigator first = Started();
            File.Delete(Path.Combine(_folder, FileTestSaves.FileName));
            Navigator next = Started();

            foreach ((Navigator navigator, string start) in new[] { (first, "the first start"), (next, "the next start, without the closed test's file") })
            {
                Assert.That(HomeOf(navigator).Next, Is.EqualTo(Option.Some(new LevelNumber(35))), "the next level at " + start);
                Assert.That(HomeOf(navigator).Stars.Total, Is.Zero, "the stars at " + start);
                Assert.That(navigator.Gold, Is.EqualTo(new Gold(640)), "the gold at " + start);
                Assert.That(navigator.Settings.SlideBy, Is.EqualTo(SlideBy.Tap), "how a piece is sent out at " + start);
                Assert.That(navigator.Settings.Speed.Percent, Is.EqualTo(80), "the motion speed at " + start);
            }
        }

        [Test]
        public void What_the_player_changed_is_there_at_the_next_start()
        {
            Navigator first = Started();
            first.ChangeSettings(first.Settings.WithSlideBy(SlideBy.Tap));

            Assert.That(Started().Settings.SlideBy, Is.EqualTo(SlideBy.Tap));
        }

        /// <summary>In a build that has the words of every language, on a phone set to French.</summary>
        [Test]
        public void The_game_speaks_the_phone_s_language_until_the_player_chooses_one_and_that_one_at_the_next_start()
        {
            LanguageDesk first = LanguagesOnAFrenchPhone();
            Language atFirst = first.Words.Language;
            StoreStart.NavigatorIn(_folder, PlayDataKeeper.Open(_folder, Version), new FailAnalystOnAWorker(), first).Speak(Language.Spanish);

            Assert.That(atFirst, Is.EqualTo(Language.French), "the language before the choice");
            Assert.That(Copy.Language, Is.EqualTo(Language.Spanish), "the language after it");
            Assert.That(LanguagesOnAFrenchPhone().Words.Language, Is.EqualTo(Language.Spanish), "the language at the next start");
        }

        /// <summary>The commit that opens the store, the ads and the online pages to every player opens these with them.</summary>
        [Test]
        public void The_game_has_its_levels_alone()
        {
            TestSave pastLevel20 = Enumerable.Range(1, 30).Aggregate(
                TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(31)), (save, level) => save.WithLevelWon(new LevelNumber(level), StarRating.Three));
            new CampaignSaves(new FileCampaignSave(_folder), new ResourcesLevelTexts()).Write(pastLevel20);

            Navigator navigator = Started();
            AppScreen.Home home = HomeOf(navigator);
            navigator.Play();

            Assert.That(home.Next, Is.EqualTo(Option.Some(new LevelNumber(31))), "the next level");
            Assert.That(home.DailyTicket.HasValue, Is.False, "whether the Daily Lot is open");
            Assert.That(home.DuelTicket.HasValue, Is.False, "whether the duels are open");
            Assert.That(home.ShopPlate.HasValue, Is.False, "whether the shop is open");
            Assert.That(navigator.LivesNow().HasValue, Is.False, "whether lives count");
            Assert.That(navigator.Stats.HasValue, Is.False, "whether there are stats");
            Assert.That(navigator.HasInsight, Is.False, "whether there is Insight");
        }

        /// <summary>The campaign's Level 10 is the first with tarps, and its tags are all of one kind.</summary>
        [Test]
        public void The_first_tag_is_explained_once_and_not_again_at_the_next_start()
        {
            new CampaignSaves(new FileCampaignSave(_folder), new ResourcesLevelTexts()).Write(TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(10)));
            Navigator first = Started();
            first.Play();
            NewTagPicture tag = first.NewTag.TryGet(out NewTagPicture? shown) ? shown : throw new AssertionException("Level 10 explains no tag.");
            first.TagExplained(tag.Kind);

            Navigator next = Started();
            next.Play();

            Assert.That(tag.Kind, Is.EqualTo(TagKind.NotAColour), "the kind of tag explained");
            Assert.That(first.NewTag.HasValue, Is.False, "whether another card follows it");
            Assert.That(next.NewTag.HasValue, Is.False, "whether the next start explains it again");
        }

        [Test]
        public void Each_save_the_game_cannot_play_on_from_has_a_place_of_its_own_and_past_the_fifth_the_last_makes_way()
        {
            foreach (string text in new[] { "one", "two", "three", "four", "five", "six" })
            {
                File.WriteAllText(SavePath, text);
                LogAssert.Expect(LogType.Warning, new Regex("cannot play on from the campaign's save"));

                Assert.That(HomeOf(Started()).Next, Is.EqualTo(Option.Some(new LevelNumber(1))), "the next level over the save " + text);
                Assert.That(File.Exists(SavePath), Is.False, "whether the save " + text + " is still in the game's way");
            }

            Assert.That(
                Directory.GetFiles(_folder, FileCampaignSave.FileName + ".*").OrderBy(path => path, System.StringComparer.Ordinal).Select(File.ReadAllText),
                Is.EqualTo(new[] { "one", "two", "three", "four", "six" }),
                "the saves put aside, by their names");
        }

        private string SavePath => Path.Combine(_folder, FileCampaignSave.FileName);

        private Navigator Started() =>
            StoreStart.NavigatorIn(_folder, PlayDataKeeper.Open(_folder, Version), new FailAnalystOnAWorker(), LanguagesOfTheBuild());

        private LanguageDesk LanguagesOfTheBuild() => new(new FileLanguageBooks(_folder), new ResourcesWordTables(), Option.Some(Language.English));

        private LanguageDesk LanguagesOnAFrenchPhone() => new(new FileLanguageBooks(_folder), LanguageSamples.Words, Option.Some(Language.French));

        private static AppScreen.Home HomeOf(Navigator navigator) =>
            navigator.Screen is AppScreen.Home home ? home : throw new AssertionException("The game does not show its home but " + navigator.Screen.GetType().Name + ".");
    }
}
