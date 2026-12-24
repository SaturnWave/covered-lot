using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The code of a player's account online (Q115, docs/online-data.md), by which the account is found when its player asks on
    /// the website that their data be deleted. It is worked out from the account's id, the same on the phone and in the tool
    /// that looks for it; it reads as a friend duel's code does, and neither is ever taken for the other.
    /// </summary>
    public sealed class PlayerCodeTests
    {
        /// <summary>The codes as another program works them out, from the first eight bytes of the id's SHA-256, by the rule the class names.</summary>
        [Theory]
        [InlineData("player-of-the-test", "WFGVJQQCMP")]
        [InlineData("another-player-of-the-test", "T7M3T2FVZB")]
        [InlineData("a", "PJZJN84YWR")]
        public void A_code_is_worked_out_from_the_account_s_id_alone(string playerId, string code)
        {
            Assert.Equal(code, PlayerCode.Of(playerId).Text);
            Assert.Equal(PlayerCode.Of(playerId), PlayerCode.Of(playerId));
        }

        [Fact]
        public void Two_thousand_accounts_have_as_many_codes_with_every_character_at_every_place()
        {
            string[] codes = Enumerable.Range(0, 2000).Select(number => PlayerCode.Of("player-" + number.ToString(CultureInfo.InvariantCulture)).Text).ToArray();

            Assert.Equal(codes.Length, codes.Distinct().Count());
            Assert.All(codes, code => Assert.Equal(10, code.Length));
            Assert.All(Enumerable.Range(0, 10), place => Assert.Equal(FriendCode.Alphabet, string.Concat(codes.Select(code => code[place]).Distinct().Order())));
        }

        [Fact]
        public void A_code_is_shown_in_two_groups_of_five()
        {
            PlayerCode code = PlayerCode.Of("player-of-the-test");

            Assert.Equal(("WFGVJ-QQCMP", "WFGVJ-QQCMP"), (code.Shown, code.ToString()));
        }

        [Theory]
        [InlineData("WFGVJQQCMP", true)]
        [InlineData("2222222222", true)]
        [InlineData("WFGVJQQCM", false)]
        [InlineData("WFGVJQQCMP2", false)]
        [InlineData("WFGVJ-QQCMP", false)]
        [InlineData("wfgvjqqcmp", false)]
        [InlineData("WFGVJQQCMA", false)]
        [InlineData("", false)]
        public void A_kept_code_reads_as_it_stands_only_when_it_is_ten_characters_of_a_code(string text, bool isCode)
        {
            Option<PlayerCode> read = PlayerCode.Parse(text);

            Assert.Equal(isCode, read.HasValue);
            Assert.True(!read.TryGet(out PlayerCode? code) || code.Text == text);
        }

        [Theory]
        [InlineData("WFGVJ-QQCMP")]
        [InlineData("wfgvj qqcmp")]
        [InlineData(" wfgvjqqcmp\n")]
        [InlineData("WFGVJ\u2013QQCMP")]
        public void A_player_writes_their_code_in_either_case_with_spaces_and_dashes(string typed)
        {
            Assert.Equal(Option.Some(PlayerCode.Of("player-of-the-test")), PlayerCode.Typed(typed));
        }

        [Theory]
        [InlineData("WFGVJ QQCM")]
        [InlineData("WFGVJ.QQCMP")]
        [InlineData("")]
        public void Written_text_that_leaves_no_code_is_none(string typed) => Assert.False(PlayerCode.Typed(typed).HasValue);

        [Fact]
        public void A_friend_duel_s_code_is_no_player_s_and_a_player_s_no_friend_duel_s()
        {
            Assert.False(PlayerCode.Typed("7KQ4MXT9").HasValue);
            Assert.False(FriendCode.Typed(PlayerCode.Of("player-of-the-test").Shown).HasValue);
        }

        [Fact]
        public void Two_codes_are_equal_when_their_texts_are()
        {
            PlayerCode code = PlayerCode.Of("a");
            var codes = new HashSet<PlayerCode> { code, PlayerCode.Of("a"), PlayerCode.Of("b") };

            Assert.Equal(2, codes.Count);
            Assert.NotEqual(code, PlayerCode.Of("b"));
            Assert.False(code.Equals(null));
        }
    }
}
