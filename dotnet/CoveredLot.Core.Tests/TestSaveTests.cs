using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The install's save (P12): who plays, the pack whose levels it counts and the next level, since item 5 the test
    /// gold, whether the first game is over and the free spares had, since item 5's win screen the stars of each level
    /// won, since item 11 the player's settings (Q169) and since P15's sounds whether they and the music are on, written
    /// as thirteen lines (format 5) and read back the same; a save of format 4, eleven lines, as the closed test's first
    /// release wrote it, reads with both on, one of format 3, eight lines, with the default settings, one of format 2,
    /// seven lines, with no stars too, and one of format 1, four lines, with no gold and no free spare as well, its
    /// first game over once its next level is past the first; anything else reads as no save. The stars stay with the
    /// save while its pack does, and the settings stay whatever the pack. A save knows whether it counts the shipped
    /// pack's levels.
    /// </summary>
    public sealed class TestSaveTests
    {
        private static readonly TesterCode Code = Parsed("K7Q2MU");

        /// <summary>Another code of form B, so that only the code tells the two testers apart.</summary>
        private static readonly TesterCode OtherCode = Parsed("K7Q2NZ");

        [Fact]
        public void A_tester_s_save_writes_thirteen_lines_and_reads_back_the_same()
        {
            LevelStars stars = LevelStars.None.Won(new LevelNumber(1), StarRating.Three).Won(new LevelNumber(2), StarRating.Two)
                .Won(new LevelNumber(4), StarRating.One).Won(new LevelNumber(5), StarRating.Three);
            TestSave save = new(new TestPlayer.Tester(Code), TestForms.PackOf(TestForm.B), new LevelNumber(12), new Gold(230), FirstGame.Completed, freeSpares: 1, stars);

            string text = TestSaveText.Write(save);

            Assert.Equal("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 32013\nslide-by drag\nmotion-speed 100\nmotion phone\nsound on\nmusic on\n", text);
            Assert.Equal(Option.Some(save), TestSaveText.Read(text));
        }

        [Theory]
        [InlineData(ShippedPack.FormA, "owner A\npack greybox-jam-1-a")]
        [InlineData(ShippedPack.FormB, "owner B\npack greybox-jam-1-b")]
        [InlineData(ShippedPack.Campaign, "owner campaign\npack campaign-jam")]
        public void An_owner_s_save_names_the_pack_they_play_with_its_id_and_reads_back_the_same(ShippedPack pack, string lines)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(pack));

            Assert.Equal("covered-lot-greybox-save 5\n" + lines + "\nnext 1\ngold 0\nfirst-game in-progress\nfree-spares 0\nstars 0\nslide-by drag\nmotion-speed 100\nmotion phone\nsound on\nmusic on\n", TestSaveText.Write(save));
            Assert.Equal(Option.Some(save), TestSaveText.Read(TestSaveText.Write(save)));
        }

        [Theory]
        [InlineData(SlideBy.Tap, 25, Motion.Reduced, SoundSwitch.Off, MusicSwitch.On, "slide-by tap\nmotion-speed 25\nmotion reduced\nsound off\nmusic on\n")]
        [InlineData(SlideBy.Drag, 150, Motion.Reduced, SoundSwitch.On, MusicSwitch.Off, "slide-by drag\nmotion-speed 150\nmotion reduced\nsound on\nmusic off\n")]
        [InlineData(SlideBy.Tap, 85, Motion.Full, SoundSwitch.Off, MusicSwitch.Off, "slide-by tap\nmotion-speed 85\nmotion full\nsound off\nmusic off\n")]
        public void A_save_s_settings_write_its_last_five_lines_and_read_back_the_same(SlideBy slideBy, int percent, Motion motion, SoundSwitch sound, MusicSwitch music, string lines)
        {
            TestSave save = TestSave.Start(new TestPlayer.Tester(Code)).WithSettings(new PlaySettings(slideBy, Speed(percent), motion, sound, music));

            string text = TestSaveText.Write(save);

            Assert.Equal("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 1\ngold 0\nfirst-game in-progress\nfree-spares 0\nstars 0\n" + lines, text);
            Assert.Equal(Option.Some(save), TestSaveText.Read(text));
        }

        [Fact]
        public void A_save_of_format_4_keeps_its_settings_and_reads_with_the_sounds_and_the_music_on()
        {
            Assert.True(TestSaveText.Read("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 32\nslide-by tap\nmotion-speed 70\nmotion reduced\n").TryGet(out TestSave? kept));

            Assert.Equal(new TestSave(new TestPlayer.Tester(Code), TestForms.PackOf(TestForm.B), new LevelNumber(12), new Gold(230), FirstGame.Completed, freeSpares: 1,
                LevelStars.None.Won(new LevelNumber(1), StarRating.Three).Won(new LevelNumber(2), StarRating.Two),
                new PlaySettings(SlideBy.Tap, Speed(70), Motion.Reduced, SoundSwitch.On, MusicSwitch.On)), kept);
        }

        [Fact]
        public void A_save_of_format_4_with_full_motion_reads_with_no_choice_of_motion_as_it_was_written_for_everybody()
        {
            Assert.True(TestSaveText.Read("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 32\nslide-by tap\nmotion-speed 70\nmotion full\n").TryGet(out TestSave? kept));

            Assert.Equal(PlaySettings.Default.WithSlideBy(SlideBy.Tap).WithSpeed(Speed(70)), kept!.Settings);
        }

        [Fact]
        public void A_save_keeps_nothing_of_what_the_phone_is_set_to()
        {
            TestSave save = TestSave.Start(new TestPlayer.Tester(Code));

            TestSave onAStillPhone = save.WithSettings(PlaySettings.Default.OnAPhoneSetTo(Motion.Reduced));

            Assert.Equal(save, onAStillPhone);
            Assert.Equal(Motion.Full, onAStillPhone.Settings.Motion);
        }

        [Fact]
        public void A_save_of_format_3_reads_with_the_default_settings()
        {
            Assert.True(TestSaveText.Read("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 32\n").TryGet(out TestSave? kept));

            Assert.Equal(new TestSave(new TestPlayer.Tester(Code), TestForms.PackOf(TestForm.B), new LevelNumber(12), new Gold(230), FirstGame.Completed, freeSpares: 1,
                LevelStars.None.Won(new LevelNumber(1), StarRating.Three).Won(new LevelNumber(2), StarRating.Two)), kept);
            Assert.Equal(PlaySettings.Default, kept!.Settings);
        }

        [Fact]
        public void A_save_of_format_2_reads_with_no_stars()
        {
            Assert.True(TestSaveText.Read("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\n").TryGet(out TestSave? kept));

            Assert.Equal(new TestSave(new TestPlayer.Tester(Code), TestForms.PackOf(TestForm.B), new LevelNumber(12), new Gold(230), FirstGame.Completed, freeSpares: 1), kept);
            Assert.Equal(LevelStars.None, kept!.Stars);
            Assert.Equal(PlaySettings.Default, kept.Settings);
        }

        [Fact]
        public void A_save_with_Level_1_won_alone_writes_its_one_digit_and_reads_back_the_same()
        {
            TestSave save = new(new TestPlayer.Tester(Code), TestForms.PackOf(TestForm.B), new LevelNumber(2), new Gold(30), FirstGame.Completed, freeSpares: 0,
                LevelStars.None.Won(new LevelNumber(1), StarRating.Two));

            string text = TestSaveText.Write(save);

            Assert.Equal("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 2\ngold 30\nfirst-game completed\nfree-spares 0\nstars 2\nslide-by drag\nmotion-speed 100\nmotion phone\nsound on\nmusic on\n", text);
            Assert.Equal(Option.Some(save), TestSaveText.Read(text));
        }

        [Fact]
        public void A_save_reads_the_stars_of_as_many_levels_as_a_level_number_reaches_and_no_more()
        {
            Assert.True(TestSaveText.Read("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars " + new string('1', 9999) + "\n").TryGet(out TestSave? most));

            Assert.Equal(Option.Some(new LevelNumber(9999)), most!.Stars.HighestWon);
            Assert.Equal(Option.Some(StarRating.One), most.Stars.Of(new LevelNumber(9999)));
            Assert.False(TestSaveText.Read("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars " + new string('1', 10000) + "\n").HasValue);
        }

        [Fact]
        public void A_save_of_format_1_reads_with_no_gold_and_no_free_spare_its_first_game_over_once_a_level_was_won()
        {
            Assert.True(TestSaveText.Read("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\n").TryGet(out TestSave? movedOn));
            Assert.True(TestSaveText.Read("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 1\n").TryGet(out TestSave? atTheStart));

            Assert.Equal(TestSave.Of(new TestPlayer.Tester(Code), new LevelNumber(12)).WithFirstGameOver(), movedOn);
            Assert.Equal(new Gold(0), movedOn!.Gold);
            Assert.Equal(FirstGame.Completed, movedOn.FirstGame);
            Assert.Equal(0, movedOn.FreeSpares);
            Assert.Equal(LevelStars.None, movedOn.Stars);
            Assert.Equal(PlaySettings.Default, movedOn.Settings);
            Assert.Equal(TestSave.Start(new TestPlayer.Tester(Code)), atTheStart);
            Assert.Equal(FirstGame.InProgress, atTheStart!.FirstGame);
        }

        [Fact]
        public void A_save_moves_on_one_thing_at_a_time_and_keeps_the_rest_its_stars_while_its_pack_stays()
        {
            TestSave start = TestSave.Start(new TestPlayer.Owner(TestForm.A));
            LevelStars stars = LevelStars.None.Won(new LevelNumber(3), StarRating.Two);
            var settings = new PlaySettings(SlideBy.Tap, Speed(70), Motion.Reduced, SoundSwitch.Off, MusicSwitch.Off);

            TestSave moved = start.WithSettings(settings).WithGold(new Gold(45)).WithFirstGameOver().WithFreeSpareHad().WithLevelWon(new LevelNumber(3), StarRating.Two);
            TestSave samePack = moved.At(new TestPlayer.Owner(TestForm.A), new LevelNumber(7));
            TestSave otherPack = moved.At(new TestPlayer.Owner(TestForm.B), new LevelNumber(7));

            Assert.Equal(new TestSave(new TestPlayer.Owner(TestForm.A), TestForms.PackOf(TestForm.A), new LevelNumber(7), new Gold(45), FirstGame.Completed, freeSpares: 1, stars, settings), samePack);
            Assert.Equal(new TestSave(new TestPlayer.Owner(TestForm.B), TestForms.PackOf(TestForm.B), new LevelNumber(7), new Gold(45), FirstGame.Completed, freeSpares: 1, LevelStars.None, settings), otherPack);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => moved.WithFreeSpareHad().WithFreeSpareHad());
        }

        [Fact]
        public void A_new_save_plays_Level_1_of_the_shipped_pack_of_the_player_s_form_next()
        {
            TestSave save = TestSave.Start(new TestPlayer.Tester(Code));

            Assert.Equal(PlaySettings.Default, save.Settings);
            Assert.Equal(1, save.Next.Value);
            Assert.Equal(TestForms.PackOf(TestForm.B), save.Pack);
            Assert.True(save.CountsTheShippedPack);
        }

        [Fact]
        public void A_save_of_another_pack_reads_back_with_that_pack_and_does_not_count_the_shipped_one()
        {
            Assert.True(TestSaveText.Read("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-0-b\nnext 40\n").TryGet(out TestSave? save));

            Assert.Equal("greybox-jam-0-b", save!.Pack.Value);
            Assert.Equal(40, save.Next.Value);
            Assert.False(save.CountsTheShippedPack);
            Assert.False(new TestSave(new TestPlayer.Tester(Code), TestForms.PackOf(TestForm.A), new LevelNumber(3)).CountsTheShippedPack);
        }

        [Theory]
        [InlineData("")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\n\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\nx")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MV\npack greybox-jam-1-b\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester k7q2mu\npack greybox-jam-1-b\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\nowner C\npack greybox-jam-1-b\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\nplayer K7Q2MU\npack greybox-jam-1-b\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack \nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack Greybox-Jam-1-B\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nbox greybox-jam-1-b\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 12\npack greybox-jam-1-b\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 0\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 012\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12345\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext -1\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 1 2\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext \n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nlast 12\n")]
        [InlineData("covered-lot-greybox-save 1\r\ntester K7Q2MU\r\npack greybox-jam-1-b\r\nnext 12\r\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 0230\nfirst-game completed\nfree-spares 1\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 12345678\nfirst-game completed\nfree-spares 1\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold -5\nfirst-game completed\nfree-spares 1\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game done\nfree-spares 1\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 3\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\nfirst-game completed\ngold 230\nfree-spares 1\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 0\ngold 230\nfirst-game completed\nfree-spares 1\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 4\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 30\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 00\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars \n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars x\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3 2\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars -1\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstar 3\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\r\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nstars 3\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\n")]
        [InlineData("covered-lot-greybox-save 3\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by swipe\nmotion-speed 100\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by Tap\nmotion-speed 100\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by \nmotion-speed 100\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 20\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 155\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 102\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 0100\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 1000\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed -50\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 1.5\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion slow\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion phone\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion Phone\nsound on\nmusic on\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nmotion-speed 100\nslide-by drag\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\r\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\n")]
        [InlineData("covered-lot-greybox-save 4\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound on\nmusic on\n")]
        [InlineData("covered-lot-greybox-save 6\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound on\nmusic on\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound on\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nmusic on\nsound on\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound On\nmusic on\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound on\nmusic low\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound \nmusic on\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound yes\nmusic on\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound on\nmusic on\r\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by drag\nmotion-speed 100\nmotion full\nsound on\nmusic on\nmusic on\n")]
        [InlineData("covered-lot-greybox-save 5\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\nstars 3\nslide-by swipe\nmotion-speed 100\nmotion full\nsound on\nmusic on\n")]
        public void Any_other_text_reads_as_no_save(string text)
        {
            Assert.False(TestSaveText.Read(text).HasValue);
        }

        [Fact]
        public void Saves_and_players_are_equal_by_what_they_hold()
        {
            TestSave ownerAtThree = TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(3));

            Assert.Equal(ownerAtThree, TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(3)));
            Assert.NotEqual(ownerAtThree, TestSave.Of(new TestPlayer.Owner(TestForm.B), new LevelNumber(3)));
            Assert.NotEqual(ownerAtThree, TestSave.Of(new TestPlayer.Owner(TestForm.A), new LevelNumber(4)));
            Assert.NotEqual(ownerAtThree, new TestSave(new TestPlayer.Owner(TestForm.A), TestForms.PackOf(TestForm.B), new LevelNumber(3)));
            Assert.NotEqual(ownerAtThree, ownerAtThree.WithGold(new Gold(10)));
            Assert.NotEqual(ownerAtThree, ownerAtThree.WithFirstGameOver());
            Assert.NotEqual(ownerAtThree, ownerAtThree.WithFreeSpareHad());
            Assert.NotEqual(ownerAtThree, ownerAtThree.WithLevelWon(new LevelNumber(1), StarRating.One));
            Assert.NotEqual(ownerAtThree, ownerAtThree.WithSettings(PlaySettings.Default.WithMotion(Motion.Reduced)));
            Assert.NotEqual(ownerAtThree, ownerAtThree.WithSettings(PlaySettings.Default.WithMusic(MusicSwitch.Off)));
            Assert.Equal(ownerAtThree, ownerAtThree.WithSettings(PlaySettings.Default));
            Assert.Equal<TestPlayer>(new TestPlayer.Tester(Code), new TestPlayer.Tester(Parsed("k7q2-mu")));
            Assert.NotEqual<TestPlayer>(new TestPlayer.Tester(Code), new TestPlayer.Tester(OtherCode));
            Assert.NotEqual<TestPlayer>(new TestPlayer.Owner(TestForm.B), new TestPlayer.Tester(Code));
            Assert.Equal(TestForm.B, new TestPlayer.Tester(Code).Form);
            Assert.Equal(TestForm.B, new TestPlayer.Tester(OtherCode).Form);
        }

        private static MotionSpeed Speed(int percent) =>
            MotionSpeed.FromPercent(percent).TryGet(out MotionSpeed speed) ? speed : throw new Xunit.Sdk.XunitException(percent + "% is no motion speed.");

        private static TesterCode Parsed(string text) =>
            TesterCode.Parse(text).TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException(text + " is no code.");
    }
}
