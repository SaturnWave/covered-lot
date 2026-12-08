using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleMeta;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The install's save (P12): who plays, the pack whose levels it counts and the next level, and since item 5 the test
    /// gold, whether the first game is over and the free spares had, written as seven lines (format 2) and read back the
    /// same; a save of format 1, four lines, reads with no gold and no free spare, its first game over once its next level
    /// is past the first; anything else reads as no save. A save knows whether it counts the shipped pack's levels.
    /// </summary>
    public sealed class TestSaveTests
    {
        private static readonly TesterCode Code = Parsed("K7Q2MU");

        /// <summary>Another code of form B, so that only the code tells the two testers apart.</summary>
        private static readonly TesterCode OtherCode = Parsed("K7Q2NZ");

        [Fact]
        public void A_tester_s_save_writes_seven_lines_and_reads_back_the_same()
        {
            TestSave save = new(new TestPlayer.Tester(Code), TestForms.PackOf(TestForm.B), new LevelNumber(12), new Gold(230), FirstGame.Completed, freeSpares: 1);

            string text = TestSaveText.Write(save);

            Assert.Equal("covered-lot-greybox-save 2\ntester K7Q2MU\npack greybox-jam-1-b\nnext 12\ngold 230\nfirst-game completed\nfree-spares 1\n", text);
            Assert.Equal(Option.Some(save), TestSaveText.Read(text));
        }

        [Theory]
        [InlineData(TestForm.A, "owner A\npack greybox-jam-1-a")]
        [InlineData(TestForm.B, "owner B\npack greybox-jam-1-b")]
        public void An_owner_s_save_names_the_form_and_its_pack_and_reads_back_the_same(TestForm form, string lines)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(form));

            Assert.Equal("covered-lot-greybox-save 2\n" + lines + "\nnext 1\ngold 0\nfirst-game in-progress\nfree-spares 0\n", TestSaveText.Write(save));
            Assert.Equal(Option.Some(save), TestSaveText.Read(TestSaveText.Write(save)));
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
            Assert.Equal(TestSave.Start(new TestPlayer.Tester(Code)), atTheStart);
            Assert.Equal(FirstGame.InProgress, atTheStart!.FirstGame);
        }

        [Fact]
        public void A_save_moves_on_one_thing_at_a_time_and_keeps_the_rest()
        {
            TestSave start = TestSave.Start(new TestPlayer.Owner(TestForm.A));

            TestSave moved = start.WithGold(new Gold(45)).WithFirstGameOver().WithFreeSpareHad().At(new TestPlayer.Owner(TestForm.B), new LevelNumber(7));

            Assert.Equal(new TestSave(new TestPlayer.Owner(TestForm.B), TestForms.PackOf(TestForm.B), new LevelNumber(7), new Gold(45), FirstGame.Completed, freeSpares: 1), moved);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => moved.WithFreeSpareHad().WithFreeSpareHad());
        }

        [Fact]
        public void A_new_save_plays_Level_1_of_the_shipped_pack_of_the_player_s_form_next()
        {
            TestSave save = TestSave.Start(new TestPlayer.Tester(Code));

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
            Assert.Equal<TestPlayer>(new TestPlayer.Tester(Code), new TestPlayer.Tester(Parsed("k7q2-mu")));
            Assert.NotEqual<TestPlayer>(new TestPlayer.Tester(Code), new TestPlayer.Tester(OtherCode));
            Assert.NotEqual<TestPlayer>(new TestPlayer.Owner(TestForm.B), new TestPlayer.Tester(Code));
            Assert.Equal(TestForm.B, new TestPlayer.Tester(Code).Form);
            Assert.Equal(TestForm.B, new TestPlayer.Tester(OtherCode).Form);
        }

        private static TesterCode Parsed(string text) =>
            TesterCode.Parse(text).TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException(text + " is no code.");
    }
}
