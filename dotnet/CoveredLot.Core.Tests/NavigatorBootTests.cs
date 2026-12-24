using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Randomness;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The game's navigator at launch (P12): without a save it starts on the code screen, which only a code leaves; a
    /// tester's code keeps a save with Level 1 next and opens the code's form, the owner's code opens form A, and anything
    /// else asks again; with a save it opens the save's form at once, from Level 1 again when the save counts the levels of
    /// a pack the game no longer ships.
    /// </summary>
    public sealed class NavigatorBootTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        /// <summary>K is in place 17 of the alphabet, so this code picks form B.</summary>
        private const string FormBCode = "K7Q2MU";

        /// <summary>Form B's pack of an earlier greybox build, which the game no longer ships.</summary>
        private static readonly PackId OldPack = PackId.Parse("greybox-jam-0-b").TryGet(out PackId pack) ? pack : throw new Xunit.Sdk.XunitException("no pack id");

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
        public void A_tester_s_code_keeps_a_save_with_Level_1_next_and_opens_the_home_screen_of_the_code_s_form()
        {
            var saves = new MemorySaves();
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.EnterCode("k7q2-mu");

            TestSave save = Assert.Single(saves.Written);
            Assert.Equal(FormBCode, Assert.IsType<TestPlayer.Tester>(save.Player).Code.Text);
            Assert.Equal(1, save.Next.Value);
            Assert.Equal(new[] { ShippedPack.FormB }, catalogues.Loaded);
            var home = Assert.IsType<AppScreen.Home>(navigator.Screen);
            Assert.Equal((Option.Some(new LevelNumber(1)), ShippedCatalogue.ListedLevelCount), (home.Next, home.Levels));
            Assert.True(navigator.PlaysInOrder);
        }

        [Fact]
        public void The_owner_s_code_keeps_an_owner_s_save_and_opens_the_home_screen_of_form_A_with_its_LEVELS_plate()
        {
            var saves = new MemorySaves();
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.EnterCode("testowner2345678");

            Assert.Equal(TestSave.Start(new TestPlayer.Owner(TestForm.A)), Assert.Single(saves.Written));
            Assert.Equal(new[] { ShippedPack.FormA }, catalogues.Loaded);
            var home = Assert.IsType<AppScreen.Home>(navigator.Screen);
            Assert.Equal((Option.Some(new LevelNumber(1)), ShippedCatalogue.ListedLevelCount), (home.Next, home.Levels));
            Assert.False(navigator.PlaysInOrder);
            Assert.True(navigator.CanShowLevelList);
        }

        [Fact]
        public void With_a_tester_s_save_the_game_opens_the_home_screen_at_the_save_s_level_and_the_code_screen_is_gone()
        {
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(Code(FormBCode)), new LevelNumber(5)));
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            navigator.EnterCode("testowner2345678");

            Assert.Equal(Option.Some(new LevelNumber(5)), Assert.IsType<AppScreen.Home>(navigator.Screen).Next);
            Assert.Equal(new[] { ShippedPack.FormB }, catalogues.Loaded);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void A_save_of_a_pack_the_game_no_longer_ships_starts_again_from_Level_1_of_the_shipped_pack_kept_at_once()
        {
            var tester = new TestPlayer.Tester(Code(FormBCode));
            var saves = new MemorySaves(new TestSave(tester, OldPack, new LevelNumber(40)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            Assert.Equal(Option.Some(new LevelNumber(1)), Assert.IsType<AppScreen.Home>(navigator.Screen).Next);
            Assert.Equal(TestSave.Start(tester), Assert.Single(saves.Written));
        }

        [Fact]
        public void With_the_owner_s_save_the_game_opens_the_home_screen_of_its_form()
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.B)));
            var catalogues = new RecordingCatalogues();
            var navigator = new Navigator(saves, catalogues.Load, TestOwner);

            Assert.IsType<AppScreen.Home>(navigator.Screen);
            Assert.Equal(new[] { ShippedPack.FormB }, catalogues.Loaded);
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
    }
}
