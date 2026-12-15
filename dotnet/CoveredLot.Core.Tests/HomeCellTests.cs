using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// How the home's strip shows each level's cell (Q181): the next level's cream; passed for the levels a tester has passed
    /// in order and for those the owner has won, from their list too; locked for the rest; and none locked once every level
    /// is done. And which cells play their level: the next level's, a passed level's on the owner's home alone, a locked
    /// level's never.
    /// </summary>
    public sealed class HomeCellTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>K is in place 17 of the alphabet, so this code picks form B.</summary>
        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        [Fact]
        public void A_tester_s_levels_before_the_next_are_passed_and_those_after_it_locked()
        {
            AppScreen.Home home = HomeOf(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(5)));

            Assert.Equal(
                new[] { HomeCell.Passed, HomeCell.Passed, HomeCell.Next, HomeCell.Locked, HomeCell.Locked },
                new[] { home.CellOf(new LevelNumber(1)), home.CellOf(new LevelNumber(4)), home.CellOf(new LevelNumber(5)), home.CellOf(new LevelNumber(6)), home.CellOf(new LevelNumber(91)) });
        }

        [Fact]
        public void The_owner_s_won_levels_are_passed_after_the_next_one_too_and_the_others_after_it_locked()
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A))
                .WithLevelWon(new LevelNumber(1), StarRating.Three)
                .WithLevelWon(new LevelNumber(2), StarRating.One)
                .WithLevelWon(new LevelNumber(4), StarRating.Two);
            AppScreen.Home home = HomeOf(save);

            Assert.Equal(
                new[] { HomeCell.Passed, HomeCell.Passed, HomeCell.Next, HomeCell.Passed, HomeCell.Locked },
                new[] { home.CellOf(new LevelNumber(1)), home.CellOf(new LevelNumber(2)), home.CellOf(new LevelNumber(3)), home.CellOf(new LevelNumber(4)), home.CellOf(new LevelNumber(5)) });
        }

        [Fact]
        public void Once_every_level_is_done_none_is_locked_and_none_of_a_tester_s_plays()
        {
            AppScreen.Home home = HomeOf(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(ShippedCatalogue.ListedLevelCount + 1)));

            Assert.False(home.Next.HasValue);
            Assert.Equal(
                new[] { HomeCell.Passed, HomeCell.Passed },
                new[] { home.CellOf(new LevelNumber(1)), home.CellOf(new LevelNumber(ShippedCatalogue.ListedLevelCount)) });
            Assert.Equal(
                new[] { false, false },
                new[] { home.Plays(new LevelNumber(1)), home.Plays(new LevelNumber(ShippedCatalogue.ListedLevelCount)) });
        }

        [Fact]
        public void The_next_level_s_cell_plays_it_a_passed_level_s_only_on_the_owner_s_home_and_a_locked_level_s_never()
        {
            AppScreen.Home tester = HomeOf(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(5)));
            AppScreen.Home owner = HomeOf(TestSave.Start(new TestPlayer.Owner(TestForm.A))
                .WithLevelWon(new LevelNumber(1), StarRating.Three)
                .WithLevelWon(new LevelNumber(2), StarRating.One)
                .WithLevelWon(new LevelNumber(4), StarRating.Two));

            Assert.False(owner.PlaysInOrder);
            Assert.True(tester.PlaysInOrder);
            Assert.Equal(
                new[] { false, true, false },
                new[] { tester.Plays(new LevelNumber(4)), tester.Plays(new LevelNumber(5)), tester.Plays(new LevelNumber(6)) });
            Assert.Equal(
                new[] { true, true, true, false },
                new[] { owner.Plays(new LevelNumber(1)), owner.Plays(new LevelNumber(3)), owner.Plays(new LevelNumber(4)), owner.Plays(new LevelNumber(5)) });
        }

        private static AppScreen.Home HomeOf(TestSave save) =>
            Assert.IsType<AppScreen.Home>(new Navigator(new MemorySaves(save), new RecordingCatalogues().Load, TestOwner).Screen);
    }
}
