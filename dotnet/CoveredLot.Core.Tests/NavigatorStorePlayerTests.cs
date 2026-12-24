using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A player of the version the store gives everyone (P15 item 9), through the navigator: the campaign from Level 1 on, in
    /// order, with no code to type; only a win opens the next level (Q126). A game made without the desks has its levels
    /// alone; with them, what the onboarding keeps back opens once the player is past Level 20, whatever an update does to the
    /// numbers. And the save of an earlier build goes on where it was, over an update of the pack too, as the closed test's does,
    /// whose levels were others (Q235).
    /// </summary>
    public sealed class NavigatorStorePlayerTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new XunitException("no code");

        private readonly MemoryCampaignFile _phone = new();

        [Fact]
        public void A_new_player_starts_at_Level_1_of_the_campaign_with_nothing_to_type()
        {
            Navigator navigator = Started(_phone, FakeLevelTexts.Shipped());

            AppScreen.Home home = Home(navigator);
            Assert.Equal((1083, Option.Some(new LevelNumber(1))), (home.Levels, home.Next));
            Assert.True(navigator.LeavesHome);
            Assert.False(navigator.CanShowLevelList);
            Assert.Empty(_phone.Written);
        }

        [Fact]
        public void Only_a_win_opens_the_next_level()
        {
            Navigator navigator = Started(_phone, FakeLevelTexts.Shipped());
            navigator.Play();
            ConcedeNext givingUp = navigator.ConcedeNext;
            bool gaveUp = navigator.Concede();
            Option<LevelNumber> afterGivingUp = Home(navigator).Next;
            int writes = _phone.Written.Count;

            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            navigator.BackToList();

            Assert.Equal((ConcedeNext.Unchanged, true), (givingUp, gaveUp));
            Assert.Equal(Option.Some(new LevelNumber(1)), afterGivingUp);
            Assert.Equal(0, writes);
            Assert.Equal(Option.Some(new LevelNumber(2)), Home(navigator).Next);
            Assert.Equal("campaign-jam-0001", Assert.IsType<PackPlace.At>(Kept(_phone).Progress.Place).Level.Value);
        }

        [Fact]
        public void After_the_last_level_the_home_has_no_next_and_the_save_says_so()
        {
            new CampaignSaves(_phone, FakeLevelTexts.Shipped()).Write(At(1083));
            Navigator navigator = Started(_phone, FakeLevelTexts.Shipped());

            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            bool hasNext = navigator.HasNext;
            navigator.BackToList();

            Assert.False(hasNext);
            Assert.False(Home(navigator).Next.HasValue);
            Assert.IsType<PackPlace.Finished>(Kept(_phone).Progress.Place);
        }

        [Fact]
        public void A_game_without_the_desks_has_its_levels_alone()
        {
            Navigator navigator = Started(new MemorySaves(Past(31)), Desks.None);
            AppScreen.Home home = Home(navigator);

            navigator.Play();

            Assert.False(home.DailyTicket.HasValue || home.DuelTicket.HasValue || home.ShopPlate.HasValue);
            Assert.False(navigator.LivesNow().HasValue);
            Assert.False(navigator.Stats.HasValue);
            Assert.False(navigator.HasInsight);
        }

        /// <summary>
        /// An update may put a new level, not won yet, where Level 20 was (Q120), so its stars do not say whether the player is
        /// past it. The owner, who plays in no order, has what it opens from its win on.
        /// </summary>
        [Theory]
        [InlineData(20, false)]
        [InlineData(21, true)]
        public void What_Level_20_opens_is_open_to_a_player_past_it_whatever_its_stars(int next, bool open)
        {
            Navigator navigator = Started(new MemorySaves(At(next)), WithLivesAndTheDailyLot());
            Navigator owner = Started(new MemorySaves(TestSave.Of(new TestPlayer.Owner(ShippedPack.Campaign), new LevelNumber(next))), WithLivesAndTheDailyLot());

            Assert.Equal((open, open), (navigator.LivesNow().HasValue, Home(navigator).DailyTicket.HasValue));
            Assert.False(owner.LivesNow().HasValue || Home(owner).DailyTicket.HasValue);
        }

        [Fact]
        public void Winning_Level_20_opens_the_lives_and_the_Daily_Lot()
        {
            Navigator navigator = Started(new MemorySaves(Past(20)), WithLivesAndTheDailyLot());
            bool before = navigator.LivesNow().HasValue || Home(navigator).DailyTicket.HasValue;

            navigator.Play();
            LotPlays.WinAtPar(InPlay(navigator));
            navigator.BackToList();

            Assert.False(before);
            Assert.True(navigator.LivesNow().HasValue && Home(navigator).DailyTicket.HasValue);
        }

        /// <summary>
        /// P15 item 9's gate: the save of the build that shipped version 1 opens in a build with version 2, which has no level
        /// where Level 4 was, and goes on through version 3, which has one there again.
        /// </summary>
        [Fact]
        public void The_save_of_an_earlier_build_goes_on_over_two_updates_of_the_pack()
        {
            var phone = new MemoryCampaignFile(EarlierSaves.OnVersionOne);
            Navigator onTwo = Started(phone, UpdatedCampaign.VersionTwo);
            AppScreen.Home home = Home(onTwo);
            int writes = phone.Written.Count;
            onTwo.Play();
            LotPlays.WinAtPar(InPlay(onTwo));
            CampaignSave kept = Kept(phone);
            AppScreen.Home later = Home(Started(phone, UpdatedCampaign.VersionThree));

            // Level 13 is Level 12 now; the 3 stars of the level that is gone still count.
            Assert.Equal((1083, Option.Some(new LevelNumber(12)), 25), (home.Levels, home.Next, home.Stars.Total));
            Assert.Equal((SlideBy.Tap, Motion.Reduced, SoundSwitch.Off), (onTwo.Settings.SlideBy, onTwo.Settings.Motion, onTwo.Settings.Sound));
            Assert.Equal(1, writes);
            Assert.True(kept.Gold.Value > 415);
            Assert.Equal((2, "campaign-jam-0003"), (kept.Progress.Version.Value, Assert.Single(kept.Progress.LeftTheMap).Level.Value));
            Assert.Equal((1085, Option.Some(new LevelNumber(14)), 28), (later.Levels, later.Next, later.Stars.Total));
            Assert.Equal(Option.Some(StarRating.Three), later.Stars.Of(new LevelNumber(4)));
        }

        /// <summary>Q235: the full version's boards are others than the closed test's, so the levels before theirs have no stars yet and can be played.</summary>
        [Fact]
        public void A_player_of_the_closed_test_plays_on_at_their_level_and_can_win_the_ones_before_it()
        {
            TestSave closedTests = TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(35)).WithFirstGameOver();
            var texts = FakeLevelTexts.Shipped();
            var navigator = new Navigator(
                new CampaignSaves(_phone, texts, () => Option.Some(closedTests)), pack => LevelCatalogue.Load(texts, pack), TestOwner);
            AppScreen.Home home = Home(navigator);

            navigator.Play(new LevelNumber(3));
            LotPlays.WinAtPar(InPlay(navigator));
            navigator.BackToList();
            AppScreen.Home later = Home(navigator);

            Assert.Equal((1083, Option.Some(new LevelNumber(35)), 0), (home.Levels, home.Next, home.Stars.Total));
            Assert.Equal((Option.Some(new LevelNumber(35)), 3), (later.Next, later.Stars.Total));
        }

        private static Navigator Started(ICampaignFile phone, ILevelTexts texts) =>
            new(new CampaignSaves(phone, texts), pack => LevelCatalogue.Load(texts, pack), TestOwner);

        private static Navigator Started(ITestSaves saves, Desks desks) => new(
            saves,
            pack => LevelCatalogue.Load(new DiskLevelTexts(), pack),
            TestOwner,
            new ManualClock(0),
            new RecordingAttemptLog(),
            new RecordingOfferBook(),
            new LaterAnalyst(),
            desks);

        private static Desks WithLivesAndTheDailyLot() =>
            Desks.None.With(new LivesDesk(new MemoryLivesBooks(), () => new UtcInstant(1_798_027_200))).With(KeptDailyBooks.DeskOfAPlayerNewToIt());

        private static AppScreen.Home Home(Navigator navigator) => Assert.IsType<AppScreen.Home>(navigator.Screen);

        private static GameSession InPlay(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen).Session;

        private static CampaignSave Kept(MemoryCampaignFile phone) => CampaignSaveJson.Read(phone.Read().Or(string.Empty)) is FileLoadResult<CampaignSave>.Loaded save
            ? save.Value
            : throw new XunitException("The phone keeps no save.");

        private static TestSave At(int next) => TestSave.Of(new TestPlayer.StorePlayer(), new LevelNumber(next)).WithFirstGameOver();

        /// <summary>A player with every level before the next won with three stars.</summary>
        private static TestSave Past(int next) =>
            Enumerable.Range(1, next - 1).Aggregate(At(next), (save, level) => save.WithLevelWon(new LevelNumber(level), StarRating.Three));
    }
}
