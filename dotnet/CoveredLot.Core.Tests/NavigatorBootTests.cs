using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The game's navigator at launch (P12): without a save it starts on the code screen, which only a code leaves; a
    /// tester's code keeps a save with Level 1 next and opens the code's form, the owner's code opens form A, and anything
    /// else asks again; with a save it opens the save's form at once.
    /// </summary>
    public sealed class NavigatorBootTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>K is in place 17 of the alphabet, so this code picks form B.</summary>
        private const string FormBCode = "K7Q2MU";

        [Fact]
        public void Without_a_save_the_game_starts_on_the_code_screen_which_no_level_action_leaves()
        {
            var saves = new MemorySaves();
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.Open(1);
            navigator.Next();
            navigator.Again();
            navigator.BackToList();

            Assert.False(Assert.IsType<AppScreen.FirstLaunch>(navigator.Screen).AfterAWrongCode);
            Assert.Empty(catalogues.Loaded);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void A_wrong_code_asks_again_and_keeps_nothing()
        {
            var saves = new MemorySaves();
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.EnterCode("K7Q2MV");

            Assert.True(Assert.IsType<AppScreen.FirstLaunch>(navigator.Screen).AfterAWrongCode);
            Assert.Empty(catalogues.Loaded);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void A_tester_s_code_keeps_a_save_with_Level_1_next_and_opens_the_code_s_form()
        {
            var saves = new MemorySaves();
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.EnterCode("k7q2-mu");

            TestSave save = Assert.Single(saves.Written);
            Assert.Equal(FormBCode, Assert.IsType<TestPlayer.Tester>(save.Player).Code.Text);
            Assert.Equal(1, save.Next.Value);
            Assert.Equal(new[] { TestForm.B }, catalogues.Loaded);
            Assert.Equal(ShippedCatalogue.ListedLevelCount + 1, Assert.IsType<AppScreen.LevelList>(navigator.Screen).Entries.Count);
        }

        [Fact]
        public void The_owner_s_code_keeps_an_owner_s_save_and_opens_form_A()
        {
            var saves = new MemorySaves();
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.EnterCode("testowner2345678");

            Assert.Equal(new TestSave(new TestPlayer.Owner(TestForm.A), new LevelNumber(1)), Assert.Single(saves.Written));
            Assert.Equal(new[] { TestForm.A }, catalogues.Loaded);
            Assert.IsType<AppScreen.LevelList>(navigator.Screen);
        }

        [Fact]
        public void With_a_save_the_game_opens_its_form_at_once_and_the_code_screen_is_gone()
        {
            var saves = new MemorySaves(new TestSave(new TestPlayer.Tester(Code(FormBCode)), new LevelNumber(5)));
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.EnterCode("testowner2345678");

            Assert.IsType<AppScreen.LevelList>(navigator.Screen);
            Assert.Equal(new[] { TestForm.B }, catalogues.Loaded);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void A_form_whose_catalogue_did_not_load_shows_the_problem_screen_after_the_code()
        {
            var saves = new MemorySaves();
            var navigator = new Navigator(saves, _ => LevelCatalogue.Load(FakeLevelTexts.Nothing, TestForm.A), TestOwner);

            navigator.EnterCode(FormBCode);
            navigator.BackToList();

            Assert.IsType<AppScreen.Problems>(navigator.Screen);
            Assert.Single(saves.Written);
        }

        private static TesterCode Code(string text) =>
            TesterCode.Parse(text).TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException(text + " is no code.");

        /// <summary>A save kept in memory, with every save written in order.</summary>
        private sealed class MemorySaves : ITestSaves
        {
            private Option<TestSave> _kept;

            public MemorySaves()
            {
            }

            public MemorySaves(TestSave kept) => _kept = Option.Some(kept);

            public List<TestSave> Written { get; } = new();

            public Option<TestSave> Read() => _kept;

            public void Write(TestSave save)
            {
                Written.Add(save);
                _kept = Option.Some(save);
            }
        }

        /// <summary>The shipped catalogues, with each form the navigator asked for in order.</summary>
        private sealed class RecordingCatalogues
        {
            public List<TestForm> Loaded { get; } = new();

            public CatalogueResult Load(TestForm form)
            {
                Loaded.Add(form);
                return LevelCatalogue.Load(new DiskLevelTexts(), form);
            }
        }
    }
}
