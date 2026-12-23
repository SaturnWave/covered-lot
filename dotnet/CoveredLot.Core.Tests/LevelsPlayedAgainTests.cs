using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Rules;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Levels played again (Q212): a passed level from its cell on the home screen, and one just won with Again. A new win
    /// changes the level's stars only when it beats them (Q120), pays only 5 gold for each star it adds (Q125), so nothing,
    /// with no gold told, when it adds none, and leaves the next level where it was, which its Next opens on the way. A
    /// level given up and won later pays in full, as it was never won. Giving up a level played again changes nothing kept.
    /// The owner's wins pay alike.
    /// </summary>
    public sealed class LevelsPlayedAgainTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        private static readonly LevelNumber LevelFour = new(4);

        private static readonly LevelNumber LevelFive = new(5);

        [Fact]
        public void A_win_again_that_adds_no_star_pays_nothing_and_changes_nothing_kept()
        {
            TestSave kept = TesterAtLevelFive().WithLevelWon(LevelFour, StarRating.Three);
            Fixture fixture = PlayedFromTheHome(kept, LevelFour);

            WinWithThreeStars(fixture.Playing);

            Assert.All(fixture.Saves.Written, save => Assert.Equal(kept, save));
            Assert.Equal(kept.Gold, fixture.Navigator.Gold);
            Assert.Empty(fixture.Book.Told);
            Assert.Equal(new Gold(0), Assert.Single(fixture.Log.Paid));
            Assert.True(fixture.Navigator.HasNext);
            Assert.Equal(5, Assert.IsType<AppScreen.Playing>(fixture.Navigator.Next().Or(fixture.Playing)).Index);
        }

        [Theory]
        [InlineData(StarRating.One, 10)]
        [InlineData(StarRating.Two, 5)]
        public void A_win_again_with_more_stars_keeps_them_and_pays_5_for_each_it_adds(StarRating before, int paid)
        {
            TestSave kept = TesterAtLevelFive().WithLevelWon(LevelFour, before);
            Fixture fixture = PlayedFromTheHome(kept, LevelFour);

            WinWithThreeStars(fixture.Playing);

            Assert.Equal(kept.WithGold(new Gold(100 + paid)).WithLevelWon(LevelFour, StarRating.Three), Assert.Single(fixture.Saves.Written));
            Assert.Equal(new[] { "gold Win " + paid + " to " + (100 + paid) }, fixture.Book.Told);
            Assert.Equal(new Gold(paid), Assert.Single(fixture.Log.Paid));
        }

        [Fact]
        public void A_level_just_won_plays_again_for_nothing_more_and_the_level_after_it_stays_next()
        {
            Fixture fixture = PlayedFromTheHome(TesterAtLevelFive(), LevelFive);
            WinWithThreeStars(fixture.Playing);
            Gold afterTheFirst = fixture.Navigator.Gold;
            bool could = fixture.Navigator.CanPlayAgain;

            fixture.Navigator.Again();
            AppScreen.Playing again = Assert.IsType<AppScreen.Playing>(fixture.Navigator.Screen);
            WinWithThreeStars(again);

            Assert.True(could);
            Assert.NotSame(fixture.Playing.Session, again.Session);
            Assert.Equal(5, again.Index);
            Assert.Equal(afterTheFirst, fixture.Navigator.Gold);
            Assert.Equal(new LevelNumber(6), fixture.Saves.Written[^1].Next);
            Assert.Equal(new[] { new Gold(afterTheFirst.Value - 100), new Gold(0) }, fixture.Log.Paid);
        }

        [Fact]
        public void A_level_given_up_and_won_later_pays_in_full()
        {
            Fixture fixture = PlayedFromTheHome(TesterAtLevelFive(), LevelFive);
            Assert.True(fixture.Navigator.Concede());

            fixture.Navigator.Play(LevelFive);
            AppScreen.Playing later = Assert.IsType<AppScreen.Playing>(fixture.Navigator.Screen);
            WinWithThreeStars(later);

            Gold full = TestGold.ForWin(later.Session.Entry, StarRating.Three, Option.None<StarRating>());
            Assert.True(full.Value > 3 * TestGold.PerStar.Value);
            Assert.Equal(full, Assert.Single(fixture.Log.Paid));
            Assert.Equal(new Gold(100 + full.Value), fixture.Navigator.Gold);
            Assert.Equal(new LevelNumber(6), fixture.Saves.Written[^1].Next);
        }

        [Fact]
        public void Giving_up_a_level_played_again_changes_nothing_kept()
        {
            Fixture fixture = PlayedFromTheHome(TesterAtLevelFive().WithLevelWon(LevelFour, StarRating.Two), LevelFour);
            ConcedeNext told = fixture.Navigator.ConcedeNext;

            Assert.True(fixture.Navigator.Concede());

            Assert.Equal(ConcedeNext.Unchanged, told);
            Assert.Equal(Option.Some(LevelFive), Assert.IsType<AppScreen.Home>(fixture.Navigator.Screen).Next);
            Assert.Empty(fixture.Saves.Written);
        }

        [Fact]
        public void The_owner_s_wins_again_pay_only_the_stars_they_add_too()
        {
            TestSave kept = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithGold(new Gold(100)).WithFirstGameOver().WithLevelWon(LevelFour, StarRating.Two);
            Fixture fixture = PlayedFromTheHome(kept, LevelFour);

            WinWithThreeStars(fixture.Playing);
            fixture.Navigator.Again();
            WinWithThreeStars(Assert.IsType<AppScreen.Playing>(fixture.Navigator.Screen));

            Assert.Equal(new[] { new Gold(5), new Gold(0) }, fixture.Log.Paid);
            Assert.Equal(new Gold(105), fixture.Navigator.Gold);
        }

        /// <summary>A tester's save on form B with Level 5 next, 100 gold and the first game over.</summary>
        private static TestSave TesterAtLevelFive() =>
            TestSave.Of(new TestPlayer.Tester(FormBCode), LevelFive).WithGold(new Gold(100)).WithFirstGameOver();

        /// <summary>The save's navigator with this level opened by its cell on the home screen.</summary>
        private static Fixture PlayedFromTheHome(TestSave save, LevelNumber level)
        {
            var saves = new MemorySaves(save);
            var log = new RecordingAttemptLog();
            var book = new RecordingOfferBook();
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner, new ManualClock(0), log, book, new LaterAnalyst());
            navigator.Play(level);
            AppScreen.Playing playing = Assert.IsType<AppScreen.Playing>(navigator.Screen);
            Assert.Equal(level.Value, playing.Index);
            return new Fixture(navigator, saves, log, book, playing);
        }

        /// <summary>Wins the level in play along the winning order the engine's par search finds, which earns three stars.</summary>
        private static void WinWithThreeStars(AppScreen.Playing playing)
        {
            GameSession session = playing.Session;
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(session.Entry.Level, session.Entry.Level.Bays.AsCapacity, new NodeBudget(500_000)));
            foreach (Exit exit in found.Path)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.Equal(new Outcome.Won(), session.Outcome);
            Assert.Equal(StarRating.Three, Stars.For(session.Peak, session.Entry.PeakPar));
        }

        private sealed class Fixture
        {
            public Fixture(Navigator navigator, MemorySaves saves, RecordingAttemptLog log, RecordingOfferBook book, AppScreen.Playing playing)
            {
                Navigator = navigator;
                Saves = saves;
                Log = log;
                Book = book;
                Playing = playing;
            }

            public Navigator Navigator { get; }

            public MemorySaves Saves { get; }

            public RecordingAttemptLog Log { get; }

            public RecordingOfferBook Book { get; }

            /// <summary>The play screen as the level opened.</summary>
            public AppScreen.Playing Playing { get; }
        }
    }
}
