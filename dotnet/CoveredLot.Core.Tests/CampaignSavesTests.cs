using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using PuzzleCore.Play;
using PuzzleMeta;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The campaign's save between the navigator, which counts the levels by their numbers, and the phone, which keeps them by
    /// their slots (CampaignSaves, P15 item 9): a new install starts at once; a save reads back as it was written; an update
    /// of the pack moves the numbers and keeps the place, the stars and the gold, whether the player had the update before it
    /// or not, and a win whose level it dropped stays in the save until a level is back; a save the game cannot play on from is
    /// put aside, never written over; and a phone that played the closed test goes on from its save, which is taken over once
    /// (Q235). <see cref="UpdatedCampaign"/> says what its versions change.
    /// </summary>
    public sealed class CampaignSavesTests
    {
        private const string OnVersionOne = EarlierSaves.OnVersionOne;

        private static readonly TestSave NewPlayers = TestSave.Start(new TestPlayer.StorePlayer());

        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new XunitException("no code");

        [Fact]
        public void Without_a_save_a_new_player_starts_at_Level_1_and_nothing_is_kept_yet()
        {
            var file = new MemoryCampaignFile();

            TestSave save = Read(file, FakeLevelTexts.Shipped());

            Assert.Equal(NewPlayers, save);
            Assert.Empty(file.Written);
        }

        [Fact]
        public void The_save_names_the_levels_by_their_slots_and_not_by_their_numbers()
        {
            var file = new MemoryCampaignFile();

            new CampaignSaves(file, FakeLevelTexts.Shipped()).Write(
                At(147).WithLevelWon(new LevelNumber(145), StarRating.Two).WithLevelWon(new LevelNumber(146), StarRating.One));

            PackProgress kept = Kept(file).Progress;
            Assert.Equal(new[] { "campaign-jam-0144", "campaign-jam-0146" }, kept.Won.Select(level => level.Level.Value));
            Assert.Equal("campaign-jam-0147", Assert.IsType<PackPlace.At>(kept.Place).Level.Value);
            Assert.Equal(ShippedCampaign.Pack.PackVersion, kept.Version);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(146)]
        [InlineData(1083)]
        [InlineData(1084)]
        public void A_save_reads_back_as_it_was_written(int next)
        {
            TestSave save = Past(next).WithGold(new Gold(730)).WithFreeSpareHad()
                .WithSettings(PlaySettings.Default.WithSlideBy(SlideBy.Tap).WithMotion(Motion.Full).WithMusic(MusicSwitch.Off));
            var file = new MemoryCampaignFile();

            new CampaignSaves(file, FakeLevelTexts.Shipped()).Write(save);

            Assert.Equal(save, Read(file, FakeLevelTexts.Shipped()));
            Assert.Single(file.Written);
        }

        /// <summary>The engine's maps refuse progress with a win at or past the place, so the save never holds one.</summary>
        [Fact]
        public void The_place_kept_is_past_every_win()
        {
            var file = new MemoryCampaignFile();

            new CampaignSaves(file, FakeLevelTexts.Shipped()).Write(At(3).WithLevelWon(new LevelNumber(5), StarRating.Two));

            Assert.Equal("campaign-jam-0005", Assert.IsType<PackPlace.At>(Kept(file).Progress.Place).Level.Value);
        }

        [Fact]
        public void An_update_moves_the_numbers_and_keeps_the_place_the_stars_the_gold_and_the_settings()
        {
            var file = new MemoryCampaignFile(OnVersionOne);

            TestSave save = Read(file, UpdatedCampaign.VersionTwo);

            // Level 4's slot is gone, so each level after it has the number before its own; its 3 stars still count.
            Assert.Equal((12, "32113212313", 25), (save.Next.Value, Stars(save), save.Stars.Total));
            Assert.Equal((415, FirstGame.Completed, 2), (save.Gold.Value, save.FirstGame, save.FreeSpares));
            Assert.Equal((SlideBy.Tap, 50, Option.Some(Motion.Reduced)), (save.Settings.SlideBy, save.Settings.Speed.Percent, save.Settings.ChosenMotion));
            string written = Assert.Single(file.Written);
            Assert.Equal(new PackVersion(2), Kept(file).Progress.Version);
            Assert.Equal(save, Read(file, UpdatedCampaign.VersionTwo));
            Assert.Equal(written, Assert.Single(file.Written));
        }

        [Fact]
        public void A_win_whose_level_an_update_dropped_stays_in_the_save_and_is_back_with_a_level_there()
        {
            var file = new MemoryCampaignFile(OnVersionOne);
            var saves = new CampaignSaves(file, UpdatedCampaign.VersionTwo);
            TestSave save = saves.Read().TryGet(out TestSave? read) ? read : throw new XunitException("no save");

            saves.Write(save.At(save.Player, new LevelNumber(13)).WithLevelWon(new LevelNumber(12), StarRating.Two));
            string offTheMap = Assert.Single(Kept(file).Progress.LeftTheMap).Level.Value;
            TestSave later = Read(file, UpdatedCampaign.VersionThree);

            Assert.Equal("campaign-jam-0003", offTheMap);
            Assert.Equal((14, "3213132123132"), (later.Next.Value, Stars(later)));
            Assert.Empty(Kept(file).Progress.LeftTheMap);
        }

        [Fact]
        public void A_player_who_skipped_an_update_is_carried_through_it()
        {
            TestSave save = Read(new MemoryCampaignFile(OnVersionOne), UpdatedCampaign.VersionThree);

            Assert.Equal((13, "321313212313"), (save.Next.Value, Stars(save)));
        }

        [Fact]
        public void A_player_past_the_last_level_goes_on_with_the_first_an_update_adds_at_the_end()
        {
            var file = new MemoryCampaignFile();
            new CampaignSaves(file, FakeLevelTexts.Shipped()).Write(Past(1084));

            int afterVersionTwo = Read(file, UpdatedCampaign.VersionTwo).Next.Value;
            int afterVersionThree = Read(file, UpdatedCampaign.VersionThree).Next.Value;

            // Version 2 only adds a level behind the player, which opens unwon and blocks nothing.
            Assert.Equal((1084, 1085), (afterVersionTwo, afterVersionThree));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("{\"format\":\"covered-lot-save\",\"formatVersion\":2}", "$.formatVersion")]
        public void A_text_that_is_no_save_is_put_aside_and_a_new_player_starts(string text, string path)
        {
            Assert.StartsWith(path + ":", PutAside(text, FakeLevelTexts.Shipped()), StringComparison.Ordinal);
        }

        [Fact]
        public void A_save_that_no_map_carries_to_the_shipped_version_is_put_aside_and_a_new_player_starts()
        {
            const string Map = "campaign-jam/map-2.json";
            FakeLevelTexts two = UpdatedCampaign.VersionTwo;
            string toThree = UpdatedCampaign.VersionThree.CampaignFile("campaign-jam/map-3.json");
            string wonWhereVersionOneHasNoLevel = OnVersionOne.Replace("\"next\":12", "\"next\":146", StringComparison.Ordinal)
                .Replace("321313212313", "321313212313".PadRight(145, '0') + "1", StringComparison.Ordinal);
            string nextWhereVersionOneHasNoLevel = OnVersionOne.Replace("\"next\":12", "\"next\":145", StringComparison.Ordinal);

            Assert.Contains("version 1 of other-jam", PutAside(OnVersionOne.Replace("campaign-jam", "other-jam", StringComparison.Ordinal), two), StringComparison.Ordinal);
            Assert.Contains("version 3 of campaign-jam", PutAside(OnVersionOne.Replace("Version\":1,\"set", "Version\":3,\"set", StringComparison.Ordinal), two), StringComparison.Ordinal);
            Assert.Equal(Map + ": is missing or does not read", PutAside(OnVersionOne, two.WithoutCampaignFile(Map)));
            Assert.Equal(Map + ": is missing or does not read", PutAside(OnVersionOne, two.WithCampaignFile(Map, "{}")));
            Assert.Equal(Map + ": is a map from another version", PutAside(OnVersionOne, two.WithCampaignFile(Map, toThree)));
            Assert.Equal(Map + ": refuses the save at campaign-jam-0145", PutAside(wonWhereVersionOneHasNoLevel, two));
            Assert.Contains("version 1 of the pack has no level at", PutAside(nextWhereVersionOneHasNoLevel, FakeLevelTexts.Shipped()), StringComparison.Ordinal);
        }

        [Fact]
        public void Without_the_campaign_s_index_the_save_stays_as_it_is()
        {
            var file = new MemoryCampaignFile(OnVersionOne);
            var saves = new CampaignSaves(file, FakeLevelTexts.Shipped().WithoutCampaignFile("campaign-jam/index.json"));

            Option<TestSave> save = saves.Read();
            saves.Write(NewPlayers);

            Assert.Equal(Option.Some(NewPlayers), save);
            Assert.Empty(file.Written);
            Assert.Empty(file.OutOfTheWay);
        }

        /// <summary>The closed test had 91 levels in either of its forms, and none of the campaign's.</summary>
        [Theory]
        [InlineData(1, 1)]
        [InlineData(35, 35)]
        [InlineData(92, 92)]
        [InlineData(1085, 1084)]
        public void A_player_of_the_closed_test_goes_on_at_their_level_with_their_gold_and_settings(int reached, int next)
        {
            var file = new MemoryCampaignFile();

            TestSave save = Read(file, OfTheClosedTest(reached));

            Assert.Equal((new TestPlayer.StorePlayer(), next), (save.Player, save.Next.Value));
            Assert.Equal((640, FirstGame.Completed, 1), (save.Gold.Value, save.FirstGame, save.FreeSpares));
            Assert.Equal((SlideBy.Tap, 80), (save.Settings.SlideBy, save.Settings.Speed.Percent));
            Assert.Equal((0, true), (save.Stars.Total, save.CountsTheShippedPack));
        }

        [Fact]
        public void The_closed_test_s_save_is_taken_over_once_and_the_campaign_s_counts_from_then_on()
        {
            var file = new MemoryCampaignFile();
            TestSave first = Read(file, OfTheClosedTest(35));
            Assert.Single(file.Written);

            TestSave second = Read(file, OfTheClosedTest(60));
            new CampaignSaves(file, FakeLevelTexts.Shipped()).Write(second.At(second.Player, new LevelNumber(36)).WithLevelWon(new LevelNumber(35), StarRating.Two));
            TestSave third = Read(file, OfTheClosedTest(60));

            Assert.Equal(first, second);
            Assert.Equal((36, 2), (third.Next.Value, third.Stars.Total));
        }

        [Fact]
        public void A_player_of_the_closed_test_whose_later_save_does_not_read_is_back_at_the_level_they_came_with()
        {
            var file = new MemoryCampaignFile("?");

            TestSave save = Read(file, OfTheClosedTest(35));

            Assert.Equal((35, 640), (save.Next.Value, save.Gold.Value));
            Assert.Equal("?", Assert.Single(file.OutOfTheWay).Text);
            Assert.Equal(35, Read(file, OfTheClosedTest(35)).Next.Value);
        }

        [Fact]
        public void Without_the_campaign_s_index_the_closed_test_s_save_waits_for_a_build_that_has_it()
        {
            var file = new MemoryCampaignFile();
            var saves = new CampaignSaves(file, FakeLevelTexts.Shipped().WithoutCampaignFile("campaign-jam/index.json"), OfTheClosedTest(35));

            Option<TestSave> save = saves.Read();

            Assert.Equal(Option.Some(NewPlayers), save);
            Assert.Empty(file.Written);
            Assert.Equal(35, Read(file, OfTheClosedTest(35)).Next.Value);
        }

        /// <summary>Why the save with the text was put aside: the player starts anew, and nothing is written.</summary>
        private static string PutAside(string text, FakeLevelTexts texts)
        {
            var file = new MemoryCampaignFile(text);

            TestSave save = Read(file, texts);

            Assert.Equal(NewPlayers, save);
            Assert.Empty(file.Written);
            (string kept, string why) = Assert.Single(file.OutOfTheWay);
            Assert.Equal(text, kept);
            return why;
        }

        private static TestSave Read(MemoryCampaignFile file, FakeLevelTexts texts) => SaveOf(new CampaignSaves(file, texts));

        private static TestSave Read(MemoryCampaignFile file, Func<Option<TestSave>> closedTests) =>
            SaveOf(new CampaignSaves(file, FakeLevelTexts.Shipped(), closedTests));

        private static TestSave SaveOf(CampaignSaves saves) =>
            saves.Read().TryGet(out TestSave? save) ? save : throw new XunitException("The campaign's save is never None.");

        /// <summary>The save of a tester of form B who has reached this level, the first two of them won, with gold, a free spare had and settings of their own.</summary>
        private static Func<Option<TestSave>> OfTheClosedTest(int next) => () => Option.Some(
            TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(next))
                .WithGold(new Gold(640)).WithFirstGameOver().WithFreeSpareHad()
                .WithLevelWon(new LevelNumber(1), StarRating.Three).WithLevelWon(new LevelNumber(2), StarRating.One)
                .WithSettings(PlaySettings.Default.WithSlideBy(SlideBy.Tap).WithSpeed(MotionSpeed.FromPercent(80).Or(MotionSpeed.Normal))));

        private static CampaignSave Kept(MemoryCampaignFile file) =>
            Assert.IsType<FileLoadResult<CampaignSave>.Loaded>(CampaignSaveJson.Read(file.Read().Or(string.Empty))).Value;

        private static TestSave At(int next) => TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(next));

        /// <summary>A player with every level before the next won, with 1, 2, 3, 1, 2, 3 ... stars.</summary>
        private static TestSave Past(int next) => Enumerable.Range(1, next - 1)
            .Aggregate(At(next).WithFirstGameOver(), (save, level) => save.WithLevelWon(new LevelNumber(level), (StarRating)(((level - 1) % 3) + 1)));

        /// <summary>The stars of each level before the next, a digit each, and 0 for one not won.</summary>
        private static string Stars(TestSave save) => string.Concat(
            Enumerable.Range(1, save.Next.Value - 1).Select(level => save.Stars.Of(new LevelNumber(level)).TryGet(out StarRating rating) ? (char)('0' + (int)rating) : '0'));
    }
}
