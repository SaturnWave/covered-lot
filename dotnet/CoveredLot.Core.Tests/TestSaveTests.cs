using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Testing;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The install's save (P12): who plays and the next level, written as three lines and read back the same; anything
    /// else reads as no save.
    /// </summary>
    public sealed class TestSaveTests
    {
        private static readonly TesterCode Code = TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException("no code");

        [Fact]
        public void A_tester_s_save_writes_three_lines_and_reads_back_the_same()
        {
            var save = new TestSave(new TestPlayer.Tester(Code), new LevelNumber(12));

            string text = TestSaveText.Write(save);

            Assert.Equal("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 12\n", text);
            Assert.Equal(Option.Some(save), TestSaveText.Read(text));
        }

        [Fact]
        public void An_owner_s_save_names_the_form_and_reads_back_the_same()
        {
            var save = new TestSave(new TestPlayer.Owner(TestForm.B), new LevelNumber(1));

            Assert.Equal("covered-lot-greybox-save 1\nowner B\nnext 1\n", TestSaveText.Write(save));
            Assert.Equal(Option.Some(save), TestSaveText.Read(TestSaveText.Write(save)));
        }

        [Fact]
        public void A_new_save_plays_Level_1_next()
        {
            Assert.Equal(1, TestSave.Start(new TestPlayer.Tester(Code)).Next.Value);
        }

        [Theory]
        [InlineData("")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 12")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 12\n\n")]
        [InlineData("covered-lot-greybox-save 2\ntester K7Q2MU\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MV\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester k7q2mu\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\nowner C\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\nplayer K7Q2MU\nnext 12\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 0\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 012\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 12345\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext -1\n")]
        [InlineData("covered-lot-greybox-save 1\ntester K7Q2MU\nnext 1 2\n")]
        [InlineData("covered-lot-greybox-save 1\r\ntester K7Q2MU\r\nnext 12\r\n")]
        public void Any_other_text_reads_as_no_save(string text)
        {
            Assert.False(TestSaveText.Read(text).HasValue);
        }

        [Fact]
        public void Saves_and_players_are_equal_by_what_they_hold()
        {
            Assert.Equal(new TestSave(new TestPlayer.Owner(TestForm.A), new LevelNumber(3)), new TestSave(new TestPlayer.Owner(TestForm.A), new LevelNumber(3)));
            Assert.NotEqual(new TestSave(new TestPlayer.Owner(TestForm.A), new LevelNumber(3)), new TestSave(new TestPlayer.Owner(TestForm.B), new LevelNumber(3)));
            Assert.NotEqual(new TestSave(new TestPlayer.Owner(TestForm.A), new LevelNumber(3)), new TestSave(new TestPlayer.Owner(TestForm.A), new LevelNumber(4)));
            Assert.NotEqual<TestPlayer>(new TestPlayer.Owner(TestForm.B), new TestPlayer.Tester(Code));
            Assert.Equal(TestForm.B, new TestPlayer.Tester(Code).Form);
        }
    }
}
