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
    /// is done.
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
        public void Once_every_level_is_done_none_is_locked()
        {
            AppScreen.Home home = HomeOf(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(ShippedCatalogue.ListedLevelCount + 1)));

            Assert.False(home.Next.HasValue);
            Assert.Equal(
                new[] { HomeCell.Passed, HomeCell.Passed },
                new[] { home.CellOf(new LevelNumber(1)), home.CellOf(new LevelNumber(ShippedCatalogue.ListedLevelCount)) });
        }

        private static AppScreen.Home HomeOf(TestSave save) =>
            Assert.IsType<AppScreen.Home>(new Navigator(new MemorySaves(save), new RecordingCatalogues().Load, TestOwner).Screen);
    }
}
