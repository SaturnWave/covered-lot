using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Randomness;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's settings through the navigator (P12 item 11, Q169): a new player has the defaults, and their first
    /// save keeps them; a save's settings are the navigator's at launch; settings changed are kept in the save at once, the
    /// screen staying as it was, and go into every save after; a player who starts again from Level 1 of a new pack, and
    /// the owner switching forms, keep theirs; a navigator made over a catalogue keeps them in memory. The motion the phone
    /// is set to counts until the player chooses one, and goes into no save.
    /// </summary>
    public sealed class NavigatorSettingsTests
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private static readonly TesterCode FormBCode = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        /// <summary>Form B's pack of an earlier greybox build, which the game no longer ships.</summary>
        private static readonly PackId OldPack = PackId.Parse("greybox-jam-0-b").TryGet(out PackId pack) ? pack : throw new Xunit.Sdk.XunitException("no pack id");

        /// <summary>Settings other than the defaults in each of their five parts.</summary>
        private static readonly PlaySettings Changed = new(
            SlideBy.Tap, MotionSpeed.Normal.Slower().Slower().Slower().Slower().Slower(), Motion.Reduced, SoundSwitch.Off, MusicSwitch.Off);

        [Fact]
        public void A_new_player_has_the_default_settings_which_their_first_save_keeps()
        {
            var saves = new MemorySaves();
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            navigator.EnterCode(FormBCode.Text);

            Assert.Equal(PlaySettings.Default, navigator.Settings);
            Assert.Equal(PlaySettings.Default, Assert.Single(saves.Written).Settings);
        }

        [Fact]
        public void A_save_s_settings_are_the_navigator_s_at_launch_and_nothing_is_written()
        {
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(5)).WithSettings(Changed));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            Assert.Equal(Changed, navigator.Settings);
            Assert.Empty(saves.Written);
        }

        [Fact]
        public void Settings_changed_are_kept_in_the_save_at_once_and_the_screen_stays_as_it_was()
        {
            TestSave kept = TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(5));
            var saves = new MemorySaves(kept);
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
            AppScreen before = navigator.Screen;

            navigator.ChangeSettings(Changed);

            Assert.Equal(Changed, navigator.Settings);
            Assert.Equal(kept.WithSettings(Changed), Assert.Single(saves.Written));
            Assert.Same(before, navigator.Screen);
        }

        [Fact]
        public void Settings_changed_go_into_every_save_after()
        {
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(5)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);
            navigator.ChangeSettings(Changed);

            navigator.Play();
            bool conceded = navigator.Concede();

            Assert.True(conceded);
            Assert.Equal(2, saves.Written.Count);
            Assert.Equal(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(6)).WithSettings(Changed), saves.Written[1]);
        }

        [Fact]
        public void A_player_who_starts_again_from_Level_1_of_a_new_pack_keeps_their_settings()
        {
            var tester = new TestPlayer.Tester(FormBCode);
            var saves = new MemorySaves(new TestSave(tester, OldPack, new LevelNumber(40)).WithSettings(Changed));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            Assert.Equal(Changed, navigator.Settings);
            Assert.Equal(TestSave.Start(tester).WithSettings(Changed), Assert.Single(saves.Written));
        }

        [Fact]
        public void The_owner_switching_forms_keeps_their_settings()
        {
            var saves = new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithSettings(Changed));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            navigator.SwitchForm();

            Assert.Equal(Changed, navigator.Settings);
            Assert.Equal(TestSave.Start(new TestPlayer.Owner(TestForm.B)).WithSettings(Changed), Assert.Single(saves.Written));
        }

        [Fact]
        public void Settings_changed_on_the_code_screen_go_into_the_first_save()
        {
            var saves = new MemorySaves();
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            navigator.ChangeSettings(Changed);
            bool keptBeforeTheCode = saves.Written.Count > 0;
            navigator.EnterCode(FormBCode.Text);

            Assert.False(keptBeforeTheCode);
            Assert.Equal(Changed, Assert.Single(saves.Written).Settings);
        }

        [Fact]
        public void The_phone_s_motion_counts_until_the_player_chooses_one_and_goes_into_no_save()
        {
            var saves = new MemorySaves(TestSave.Of(new TestPlayer.Tester(FormBCode), new LevelNumber(5)));
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            navigator.PhoneIsSetTo(Motion.Reduced);
            Motion asThePhone = navigator.Settings.Motion;
            bool wrote = saves.Written.Count > 0;
            navigator.ChangeSettings(navigator.Settings.WithSlideBy(SlideBy.Tap));
            Motion stillAsThePhone = navigator.Settings.Motion;
            navigator.ChangeSettings(navigator.Settings.WithMotion(Motion.Full));

            Assert.Equal(Motion.Reduced, asThePhone);
            Assert.False(wrote);
            Assert.Equal(Motion.Reduced, stillAsThePhone);
            Assert.Equal(Motion.Full, navigator.Settings.Motion);
            Assert.Equal(PlaySettings.Default.WithSlideBy(SlideBy.Tap), saves.Written[0].Settings);
            Assert.Equal(PlaySettings.Default.WithSlideBy(SlideBy.Tap).WithMotion(Motion.Full), saves.Written[1].Settings);
        }

        [Fact]
        public void The_phone_s_motion_said_before_the_code_counts_for_the_new_player()
        {
            var saves = new MemorySaves();
            var navigator = new Navigator(saves, new RecordingCatalogues().Load, TestOwner);

            navigator.PhoneIsSetTo(Motion.Reduced);
            navigator.EnterCode(FormBCode.Text);

            Assert.Equal(Motion.Reduced, navigator.Settings.Motion);
            Assert.Equal(PlaySettings.Default, Assert.Single(saves.Written).Settings);
        }

        [Fact]
        public void A_navigator_made_over_a_catalogue_keeps_changed_settings_in_memory()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new DiskLevelTexts(), TestForm.A));

            navigator.ChangeSettings(Changed);

            Assert.Equal(Changed, navigator.Settings);
        }
    }
}
