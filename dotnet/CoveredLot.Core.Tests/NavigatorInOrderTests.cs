using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A tester plays the form's levels in order (P12, Q88): the home screen's Play opens the next level, as its cell does,
    /// and a passed level's cell opens that level once more, while a locked level's opens nothing (Q181, Q212); winning the
    /// next level keeps the one after in the save at once and opens it with Next, the level in play starts again, in play, on
    /// its fail or won, and leaving goes home; after the last level the home screen says the test is over, and its passed
    /// levels still play. The owner's wins keep their gold and stars but no next level, and a won level plays again; the owner
    /// switches forms, which the save keeps once the form has loaded. A session tells its owner once, at the tap that wins.
    /// </summary>
    public sealed class NavigatorInOrderTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>K is in place 17 of the alphabet, so this code picks form B.</summary>
        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        /// <summary>
        /// A losing order of Level 1 (the warm-up's first, the same in both forms; five bays): the blue 0, the reds 5 and 6,
        /// the yellow 8, then the yellow 3, which the two before it have freed, fill the five bays with no three of a colour.
        /// </summary>
        private static readonly byte[] LevelOneLosingOrder = { 0, 5, 6, 8, 3 };

        [Fact]
        public void Play_opens_the_next_level_and_leaving_goes_home_without_a_level_list()
        {
            Navigator navigator = TesterAt(5, out MemorySaves saves);

            navigator.Play();
            var playing = Assert.IsType<AppScreen.Playing>(navigator.Screen);
            navigator.BackToList();
            navigator.Open(1);

            Assert.Equal(5, playing.Index);
            Assert.Equal("Level 5", CatalogueDescriptions.Entry(playing.Session.Entry).Split(',')[0]);
            Assert.Equal(Option.Some(new LevelNumber(5)), Assert.IsType<AppScreen.Home>(navigator.Screen).Next);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void On_the_home_the_next_level_s_cell_and_a_passed_level_s_play_their_levels_and_a_locked_level_s_plays_nothing()
        {
            Navigator navigator = TesterAt(5, out MemorySaves saves);
            AppScreen home = navigator.Screen;

            navigator.Play(new LevelNumber(6));
            AppScreen afterTheLocked = navigator.Screen;
            navigator.Play(new LevelNumber(4));
            int passed = Assert.IsType<AppScreen.Playing>(navigator.Screen).Index;
            navigator.BackToList();
            navigator.Play(new LevelNumber(5));

            Assert.Same(home, afterTheLocked);
            Assert.Equal(4, passed);
            Assert.Equal(5, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void Winning_the_next_level_keeps_the_one_after_at_once_and_Next_opens_it()
        {
            Navigator navigator = TesterAt(5, out MemorySaves saves);
            navigator.Play();
            AppScreen.Playing playing = Assert.IsType<AppScreen.Playing>(navigator.Screen);

            Assert.False(navigator.HasNext);
            Assert.False(navigator.Next().HasValue);
            Assert.True(navigator.CanPlayAgain);
            Win(playing.Session);

            StarRating rating = Stars.For(playing.Session.Peak, playing.Session.Entry.PeakPar);
            Assert.Equal(TestGold.ForWin(playing.Session.Entry, rating, Option.None<StarRating>()), navigator.Gold);
            TestSave kept = TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(6)).WithGold(navigator.Gold).WithFirstGameOver().WithLevelWon(new LevelNumber(5), rating);
            Assert.Equal(kept, Assert.Single(saves.Written));
            Assert.True(navigator.HasNext);
            Assert.True(navigator.CanPlayAgain);
            Assert.Equal(6, Assert.IsType<AppScreen.Playing>(navigator.Next().Or(playing)).Index);
        }

        [Fact]
        public void A_level_in_play_starts_again_with_a_fresh_session()
        {
            Navigator navigator = TesterAt(5, out _);
            navigator.Play();
            AppScreen.Playing first = Assert.IsType<AppScreen.Playing>(navigator.Screen);
            first.Session.Tap(new PieceId(0));

            navigator.Again();

            AppScreen.Playing again = Assert.IsType<AppScreen.Playing>(navigator.Screen);
            Assert.NotSame(first, again);
            Assert.Equal(5, again.Index);
            Assert.IsType<TapFeedback.None>(again.Session.LastTap);
        }

        [Fact]
        public void After_the_last_level_the_home_screen_says_the_test_is_over_Play_opens_nothing_and_a_passed_level_still_plays()
        {
            Navigator navigator = TesterAt(ShippedCatalogue.ListedLevelCount, out MemorySaves saves);
            navigator.Play();
            Win(Assert.IsType<AppScreen.Playing>(navigator.Screen).Session);

            Assert.False(navigator.HasNext);
            navigator.BackToList();
            navigator.Play();

            Assert.Equal(ShippedCatalogue.ListedLevelCount + 1, Assert.Single(saves.Written).Next.Value);
            var home = Assert.IsType<AppScreen.Home>(navigator.Screen);
            Assert.False(home.Next.HasValue);
            Assert.Equal(ShippedCatalogue.ListedLevelCount, home.Levels);
            navigator.Play(new LevelNumber(1));
            Assert.Equal(1, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
        }

        [Fact]
        public void A_tester_s_failed_level_starts_again_and_keeps_no_save()
        {
            Navigator navigator = TesterAt(1, out MemorySaves saves);
            navigator.Play();
            AppScreen.Playing playing = Assert.IsType<AppScreen.Playing>(navigator.Screen);

            foreach (byte piece in LevelOneLosingOrder)
            {
                playing.Session.Tap(new PieceId(piece));
            }

            Assert.IsType<Outcome.Failed>(playing.Session.Outcome);
            Assert.False(navigator.HasNext);
            Assert.True(navigator.CanPlayAgain);
            navigator.Again();
            Assert.NotSame(playing, navigator.Screen);
            Assert.Equal(1, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void The_owner_switches_through_the_packs_and_the_save_keeps_each_but_a_tester_cannot()
        {
            var ownerSaves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            var catalogues = new RecordingCatalogues();
            var owner = new Navigator(ownerSaves, catalogues.Load, TestOwner);
            Navigator tester = TesterAt(5, out MemorySaves testerSaves);

            owner.SwitchPack();
            owner.SwitchPack();
            owner.SwitchPack();
            tester.SwitchPack();

            Assert.Equal(
                new[] { ShippedPack.FormB, ShippedPack.Campaign, ShippedPack.FormA }.Select(pack => TestSave.Start(new TestPlayer.Owner(pack))),
                ownerSaves.Written);
            Assert.Equal(new[] { ShippedPack.FormA, ShippedPack.FormB, ShippedPack.Campaign, ShippedPack.FormA }, catalogues.Loaded);
            Assert.IsType<AppScreen.LevelList>(owner.Screen);
            Assert.Empty(testerSaves.Written);
            Assert.IsType<AppScreen.Home>(tester.Screen);
        }

        [Fact]
        public void The_owner_s_switch_to_a_pack_that_did_not_load_shows_the_problems_and_the_save_keeps_the_pack_before()
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            var catalogues = new RecordingCatalogues();
            CatalogueResult FormBBroken(ShippedPack pack) =>
                pack == ShippedPack.FormA ? catalogues.Load(pack) : LevelCatalogue.Load(FakeLevelTexts.Nothing, pack);
            var navigator = new Navigator(saves, FormBBroken, TestOwner);

            navigator.SwitchPack();

            Assert.IsType<AppScreen.Problems>(navigator.Screen);
            Assert.Empty(saves.Written);
            Assert.IsType<AppScreen.Home>(new Navigator(saves, FormBBroken, TestOwner).Screen);
        }

        [Fact]
        public void The_owner_s_wins_keep_their_gold_and_stars_but_no_next_level_and_a_won_level_plays_again()
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
            navigator.Open(1);
            AppScreen.Playing playing = Assert.IsType<AppScreen.Playing>(navigator.Screen);

            Win(playing.Session);

            TestSave kept = Assert.Single(saves.Written);
            Assert.Equal(new LevelNumber(1), kept.Next);
            Assert.True(kept.Gold.Value > 0);
            Assert.True(kept.Stars.Of(new LevelNumber(1)).HasValue);
            Assert.True(navigator.CanPlayAgain);
            navigator.Again();
            AppScreen.Playing again = Assert.IsType<AppScreen.Playing>(navigator.Screen);
            Assert.NotSame(playing, again);
            Assert.Equal(1, again.Index);
        }

        [Fact]
        public void A_session_tells_its_owner_once_at_the_tap_that_wins()
        {
            CatalogueEntry levelOne = ShippedCatalogue.Entries()[1];
            int told = 0;
            var session = new GameSession(levelOne, StoppedClock.Instance, ended: _ => told++);
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(LotSolver.PeakPar(levelOne.Level, levelOne.Level.Bays.AsCapacity, new NodeBudget(200_000)));

            for (int tap = 0; tap < found.Path.Count; tap++)
            {
                Assert.Equal(0, told);
                session.Tap(found.Path[tap].Piece);
            }

            session.Tap(found.Path[0].Piece);

            Assert.IsType<Outcome.Won>(session.Outcome);
            Assert.Equal(1, told);
        }

        /// <summary>A tester's navigator of form B, whose save has this level next, on its home screen.</summary>
        private static Navigator TesterAt(int next, out MemorySaves saves)
        {
            saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(next)));
            return new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
        }

        /// <summary>Wins the session's level along the winning order the engine's par search finds.</summary>
        private static void Win(GameSession session)
        {
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(
                LotSolver.PeakPar(session.Entry.Level, session.Entry.Level.Bays.AsCapacity, new NodeBudget(200_000)));
            foreach (Exit exit in found.Path)
            {
                session.Tap(exit.Piece);
            }

            Assert.IsType<Outcome.Won>(session.Outcome);
        }
    }
}
