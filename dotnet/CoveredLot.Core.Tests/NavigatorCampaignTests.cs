using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The owner on the campaign (P15 item 9), whose levels load in parts: the home counts its 1,083 levels and plays the
    /// first not won, across the end of a part and up to the last level; its own lot is Level 1's wherever the player
    /// comes home from, with nothing read again; and a launch opens the campaign from the save.
    /// </summary>
    public sealed class NavigatorCampaignTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private readonly RecordingLevelTexts _texts = new(new DiskLevelTexts());

        [Fact]
        public void The_home_plays_on_from_the_last_level_of_a_part_to_the_first_of_the_next()
        {
            Navigator navigator = OwnerPast(25, out MemorySaves saves);
            AppScreen.Home home = Assert.IsType<AppScreen.Home>(navigator.Screen);

            navigator.Play();
            LotPlays.WinAtPar(Playing(navigator).Session);
            bool wentOn = navigator.Next().HasValue;

            Assert.Equal((1083, Option.Some(new LevelNumber(25))), (home.Levels, home.Next));
            Assert.True(wentOn);
            Assert.Equal(26, Playing(navigator).Index);
            Assert.Equal(Option.Some(StarRating.Three), saves.Written[^1].Stars.Of(new LevelNumber(25)));
            Assert.Equal(ShippedPack.Campaign, saves.Written[^1].Player.Pack);
        }

        [Fact]
        public void After_the_last_level_there_is_no_next()
        {
            Navigator navigator = OwnerPast(1083, out _);

            navigator.Play();
            LotPlays.WinAtPar(Playing(navigator).Session);
            bool hasNext = navigator.HasNext;
            navigator.BackToList();

            Assert.False(hasNext);
            Assert.Equal(Option.None<LevelNumber>(), Assert.IsType<AppScreen.Home>(navigator.Screen).Next);
        }

        [Fact]
        public void The_home_s_own_lot_is_Level_1_s_and_coming_home_reads_nothing()
        {
            Navigator navigator = OwnerPast(500, out _);
            navigator.Play();
            int read = _texts.Asked.Count;

            navigator.BackToList();

            CatalogueEntry lot = Assert.IsType<AppScreen.Home>(navigator.Screen).Attract.TryGet(out CatalogueEntry? attract) ? attract : throw new Xunit.Sdk.XunitException("no lot");
            Assert.Equal("Level 1", CatalogueDescriptions.Title(lot.Title));
            Assert.Equal(read, _texts.Asked.Count);
        }

        private static AppScreen.Playing Playing(Navigator navigator) => Assert.IsType<AppScreen.Playing>(navigator.Screen);

        /// <summary>The owner on the campaign, every level before this one won with three stars.</summary>
        private Navigator OwnerPast(int next, out MemorySaves saves)
        {
            TestSave save = Enumerable.Range(1, next - 1).Aggregate(
                TestSave.Start(new TestPlayer.Owner(ShippedPack.Campaign)).WithFirstGameOver(),
                (kept, level) => kept.WithLevelWon(new LevelNumber(level), StarRating.Three));
            saves = new MemorySaves(save);
            return new Navigator(saves, pack => LevelCatalogue.Load(_texts, pack), TestOwner);
        }
    }
}
