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
    /// The owner's home screen (Q179): their save opens it as a tester's does (their code, NavigatorBootTests); its LEVELS
    /// plate shows the level list and the list's way back shows the home again, neither keeping a save nor telling the log
    /// anything; its Play opens the first level they have not won, and a passed level's cell that level (Q181), while a
    /// locked level's cell plays nothing; and leaving a level goes back where they came from: the home for a level the home
    /// opened, Next level and Again keeping it so, and the list for one Open opened, even from the home, given up or left.
    /// A form switch stays on the list. Neither move applies to a tester, to a navigator made over a catalogue, to the
    /// code or problem screen, or to a screen it does not start from.
    /// </summary>
    public sealed class NavigatorOwnerHomeTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>K is in place 17 of the alphabet, so this code picks form B.</summary>
        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        [Fact]
        public void The_LEVELS_plate_shows_the_list_and_its_way_back_the_home_with_no_save_kept_and_nothing_told()
        {
            var log = new RecordingAttemptLog();
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner, new ManualClock(0), log);

            Assert.IsType<AppScreen.Home>(navigator.Screen);
            Assert.True(navigator.CanShowLevelList);
            Assert.False(navigator.CanShowHome);
            navigator.ShowLevelList();
            AppScreen.LevelList list = Assert.IsType<AppScreen.LevelList>(navigator.Screen);
            Assert.False(navigator.CanShowLevelList);
            Assert.True(navigator.CanShowHome);
            navigator.ShowHome();

            Assert.Equal(ShippedCatalogue.ListedLevelCount + 1, list.Entries.Count);
            Assert.IsType<AppScreen.Home>(navigator.Screen);
            Assert.Empty(saves.Written);
            Assert.Empty(log.Told);
        }

        [Fact]
        public void The_owner_s_home_plays_the_first_level_they_have_not_won_and_shows_the_stars_of_those_they_have()
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A))
                .WithLevelWon(new LevelNumber(1), StarRating.Three)
                .WithLevelWon(new LevelNumber(2), StarRating.One)
                .WithLevelWon(new LevelNumber(4), StarRating.Two);
            var navigator = new Navigator(new MemorySaves(save), new RecordingCatalogues().Load, TestOwner);
            AppScreen.Home home = Assert.IsType<AppScreen.Home>(navigator.Screen);

            navigator.Play();

            Assert.Equal(Option.Some(new LevelNumber(3)), home.Next);
            Assert.Equal(Option.Some(StarRating.Two), home.Stars.Of(new LevelNumber(4)));
            Assert.Equal(3, Assert.IsType<AppScreen.Playing>(navigator.Screen).Index);
        }

        [Fact]
        public void A_passed_level_s_cell_plays_that_level_which_goes_back_home_and_a_locked_level_s_plays_nothing()
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A))
                .WithLevelWon(new LevelNumber(1), StarRating.Three)
                .WithLevelWon(new LevelNumber(2), StarRating.One);
            var saves = new MemorySaves(save);
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
            AppScreen home = navigator.Screen;

            navigator.Play(new LevelNumber(4));
            AppScreen afterLocked = navigator.Screen;
            navigator.Play(new LevelNumber(2));
            AppScreen.Playing playing = Assert.IsType<AppScreen.Playing>(navigator.Screen);
            bool leavesHome = navigator.LeavesHome;
            navigator.BackToList();

            Assert.Same(home, afterLocked);
            Assert.Equal(2, playing.Index);
            Assert.True(leavesHome);
            Assert.Equal(Option.Some(new LevelNumber(3)), Assert.IsType<AppScreen.Home>(navigator.Screen).Next);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void A_level_Play_opened_goes_back_home_after_Next_level_where_the_home_plays_the_level_after_the_wins()
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
            navigator.Play();
            AppScreen.Playing first = Assert.IsType<AppScreen.Playing>(navigator.Screen);
            Assert.True(navigator.LeavesHome);
            Win(first.Session);
            AppScreen.Playing second = navigator.Next().TryGet(out AppScreen.Playing? next) ? next : throw new Xunit.Sdk.XunitException("Next level did not open.");
            Assert.True(navigator.LeavesHome);
            Win(second.Session);
            navigator.Again();
            Assert.True(navigator.LeavesHome);

            navigator.BackToList();

            Assert.Equal((1, 2), (first.Index, second.Index));
            Assert.Equal(Option.Some(new LevelNumber(3)), Assert.IsType<AppScreen.Home>(navigator.Screen).Next);
            Assert.Equal(2, saves.Written.Count);
            Assert.All(saves.Written, kept => Assert.Equal(new LevelNumber(1), kept.Next));
        }

        [Fact]
        public void A_level_Open_opened_goes_back_to_the_list_even_from_the_home_and_given_up_one_goes_back_where_it_came_from()
        {
            var navigator = new Navigator(new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A))), new RecordingCatalogues().Load, TestOwner);

            navigator.Open(1);
            Assert.False(navigator.LeavesHome);
            navigator.BackToList();
            Assert.IsType<AppScreen.LevelList>(navigator.Screen);
            navigator.ShowHome();
            navigator.Play();
            Assert.True(navigator.Concede());
            Assert.IsType<AppScreen.Home>(navigator.Screen);
            navigator.ShowLevelList();
            navigator.Open(2);
            Assert.True(navigator.Concede());

            Assert.IsType<AppScreen.LevelList>(navigator.Screen);
        }

        [Fact]
        public void A_form_switch_stays_on_the_list_and_its_way_back_shows_the_other_form_s_home_with_no_level_won()
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(1), StarRating.Three));
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.ShowLevelList();
            navigator.SwitchForm();
            Assert.IsType<AppScreen.LevelList>(navigator.Screen);
            Assert.True(navigator.CanShowHome);
            navigator.ShowHome();

            Assert.Equal(new[] { TestForm.A, TestForm.B }, catalogues.Loaded);
            Assert.Equal(Option.Some(new LevelNumber(1)), Assert.IsType<AppScreen.Home>(navigator.Screen).Next);
            Assert.Equal(TestForm.B, Assert.IsType<TestPlayer.Owner>(Assert.Single(saves.Written).Player).Form);
        }

        [Fact]
        public void Neither_move_applies_to_a_tester_a_navigator_over_a_catalogue_the_code_or_problem_screen_or_another_screen()
        {
            var tester = new Navigator(new MemorySaves(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(5))), new RecordingCatalogues().Load, TestOwner);
            var overCatalogue = new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A));
            var codeScreen = new Navigator(new MemorySaves(), new RecordingCatalogues().Load, TestOwner);
            var problems = new Navigator(new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A))), form => LevelCatalogue.Load(FakeLevelTexts.Nothing, form), TestOwner);
            var owner = new Navigator(new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A))), new RecordingCatalogues().Load, TestOwner);

            foreach (Navigator navigator in new[] { tester, overCatalogue, codeScreen, problems })
            {
                AppScreen before = navigator.Screen;
                Assert.False(navigator.CanShowLevelList);
                Assert.False(navigator.CanShowHome);
                navigator.ShowLevelList();
                navigator.ShowHome();
                Assert.Same(before, navigator.Screen);
            }

            AppScreen home = owner.Screen;
            owner.ShowHome();
            Assert.Same(home, owner.Screen);
            owner.ShowLevelList();
            AppScreen list = owner.Screen;
            owner.ShowLevelList();
            Assert.Same(list, owner.Screen);
            owner.Open(1);
            AppScreen playing = owner.Screen;
            Assert.False(owner.CanShowLevelList);
            Assert.False(owner.CanShowHome);
            owner.ShowLevelList();
            owner.ShowHome();
            Assert.Same(playing, owner.Screen);
            Assert.True(tester.LeavesHome);
            Assert.False(overCatalogue.LeavesHome);
        }

        /// <summary>Wins the session's level along the winning order the engine's par search finds.</summary>
        private static void Win(GameSession session)
        {
            PeakParResult.Found found = Assert.IsType<PeakParResult.Found>(
                LotSolver.PeakPar(session.Entry.Level, session.Entry.Level.Bays.AsCapacity, new NodeBudget(500_000)));
            foreach (Exit exit in found.Path)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.IsType<Outcome.Won>(session.Outcome);
        }
    }
}
