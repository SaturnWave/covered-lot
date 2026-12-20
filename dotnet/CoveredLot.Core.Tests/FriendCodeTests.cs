using System;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A friend duel's code (Q196, docs/duel-server.md section 5): eight of 28 digits and capitals, with none that readers
    /// confuse and no vowel. The answers and the server read it as it stands; a friend may type it in either case, with
    /// spaces and dashes. The module draws each at random from the whole alphabet, and its item's id is one Cloud Save takes.
    /// </summary>
    public sealed class FriendCodeTests
    {
        [Fact]
        public void The_alphabet_is_28_digits_and_capitals_without_the_confused_ones_and_the_vowels()
        {
            string leftOut = string.Concat("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".Except(FriendCode.Alphabet));

            Assert.Equal("01AEILOU", leftOut);
            Assert.Equal((28, 28), (FriendCode.Alphabet.Length, FriendCode.Alphabet.Distinct().Count()));
        }

        [Theory]
        [InlineData("7KQ4MXT9", true)]
        [InlineData("22222222", true)]
        [InlineData("7KQ4MXT", false)]
        [InlineData("7KQ4MXT99", false)]
        [InlineData("7KQ4 MXT9", false)]
        [InlineData("7kq4mxt9", false)]
        [InlineData("7KQ4MXT0", false)]
        [InlineData("7KQ4MXTA", false)]
        [InlineData("7KQ4MXT\u0130", false)]
        [InlineData("", false)]
        public void A_code_reads_as_it_stands_only_when_it_is_eight_characters_of_the_alphabet(string text, bool isCode)
        {
            Option<FriendCode> read = FriendCode.Parse(text);

            Assert.Equal(isCode, read.HasValue);
            Assert.True(!read.TryGet(out FriendCode? code) || (code.Text == text && code.ToString() == text));
        }

        [Theory]
        [InlineData("7KQ4MXT9")]
        [InlineData("7kq4 mxt9")]
        [InlineData(" 7KQ4-MXT9\n")]
        [InlineData("7KQ4\u2013mxt9")]
        [InlineData("\u200B7KQ4\u00A0MXT9\uFEFF")]
        public void A_friend_types_a_code_in_either_case_with_spaces_dashes_and_invisible_characters(string typed)
        {
            Assert.True(FriendCode.Typed(typed).TryGet(out FriendCode? code));
            Assert.Equal("7KQ4MXT9", code.Text);
        }

        [Theory]
        [InlineData("7KQ4 MXT")]
        [InlineData("7KQ4 MXT9 2")]
        [InlineData("7KQ4.MXT9")]
        [InlineData("7KQ4 MXT1")]
        [InlineData("")]
        public void Typed_text_that_leaves_no_code_is_none(string typed) => Assert.False(FriendCode.Typed(typed).HasValue);

        [Fact]
        public void Two_codes_are_equal_when_their_texts_are()
        {
            FriendCode code = Parsed("7KQ4MXT9");

            Assert.Equal(code, Parsed("7KQ4MXT9"));
            Assert.Equal(code.GetHashCode(), Parsed("7KQ4MXT9").GetHashCode());
            Assert.NotEqual(code, Parsed("7KQ4MXT8"));
            Assert.False(code.Equals(null));
        }

        [Fact]
        public void The_module_draws_codes_from_the_whole_alphabet_and_none_twice_in_a_thousand()
        {
            FriendCode[] drawn = Enumerable.Range(0, 1000).Select(_ => FriendCodes.New()).ToArray();

            Assert.Equal(drawn.Length, drawn.Distinct().Count());
            Assert.Equal(FriendCode.Alphabet, string.Concat(drawn.SelectMany(code => code.Text).Distinct().OrderBy(character => character)));
        }

        [Fact]
        public void A_code_s_item_is_named_by_the_code_within_Cloud_Save_s_rules_and_is_no_duel_s_and_no_pool_s()
        {
            string item = DuelItems.OfCode(Parsed("7KQ4MXT9"));

            Assert.Equal("test-duel-code-7KQ4MXT9", item);
            Assert.Matches("^[A-Za-z0-9_-]{1,50}$", item);
            Assert.False(DuelItems.DuelOf(item).HasValue);
        }

        private static FriendCode Parsed(string text) =>
            FriendCode.Parse(text).TryGet(out FriendCode? code) ? code : throw new Xunit.Sdk.XunitException(text + " is no code.");
    }
}
