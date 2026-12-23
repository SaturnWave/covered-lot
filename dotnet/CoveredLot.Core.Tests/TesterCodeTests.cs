using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Testing;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A tester's code (P12): six characters of the 31-character alphabet, the last a check character that catches any one
    /// wrong character and any two neighbours swapped; typed or pasted in any case, with spaces, dashes and invisible format
    /// characters of any kind; and its first character's place picks the form, A when even.
    /// </summary>
    public sealed class TesterCodeTests
    {
        [Fact]
        public void The_alphabet_is_31_characters_without_0_1_I_L_and_O()
        {
            Assert.Equal(31, TesterCode.Alphabet.Length);
            Assert.Equal(TesterCode.Alphabet.Length, TesterCode.Alphabet.Distinct().Count());
            Assert.DoesNotContain(TesterCode.Alphabet, character => "01ILO".Contains(character, StringComparison.Ordinal));
            Assert.All(TesterCode.Alphabet, character => Assert.True(char.IsDigit(character) || char.IsUpper(character)));
        }

        [Fact]
        public void A_made_code_is_its_five_places_and_their_check_character_and_reads_back_as_itself()
        {
            TesterCode made = TesterCode.Made(new[] { 17, 5, 21, 0, 18 });

            Assert.Equal("K7Q2MU", made.Text);
            Assert.True(TesterCode.Parse(made.Text).TryGet(out TesterCode? parsed));
            Assert.Equal(made, parsed);
            Assert.Equal(TestForm.B, made.Form);
            Assert.Equal(TestForm.A, TesterCode.Made(new[] { 0, 1, 2, 3, 4 }).Form);
        }

        [Fact]
        public void A_code_is_made_from_five_places_of_the_alphabet_alone()
        {
            Assert.Throws<ArgumentException>(() => TesterCode.Made(new[] { 0, 1, 2, 3 }));
            Assert.Throws<ArgumentException>(() => TesterCode.Made(new[] { 0, 1, 2, 3, 4, 5 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => TesterCode.Made(new[] { 0, 1, 2, 3, 31 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => TesterCode.Made(new[] { -1, 1, 2, 3, 4 }));
        }

        [Fact]
        public void The_check_character_is_the_weighted_sum_of_the_places_modulo_31()
        {
            // 23456: places 0 to 4, 1*0 + 2*1 + 3*2 + 4*3 + 5*4 = 40, 40 mod 31 = 9, the alphabet's B.
            // K7Q2M: places 17, 5, 21, 0, 18, 17 + 10 + 63 + 0 + 90 = 180, 180 mod 31 = 25, the alphabet's U.
            Assert.Equal('B', TesterCode.CheckCharacterOf("23456"));
            Assert.Equal('U', TesterCode.CheckCharacterOf("K7Q2M"));
        }

        [Fact]
        public void A_code_parses_in_capitals_whatever_its_case_spaces_and_hyphens()
        {
            Assert.Equal("K7Q2MU", Parsed("K7Q2MU").Text);
            Assert.Equal("K7Q2MU", Parsed("k7q2mu").Text);
            Assert.Equal("K7Q2MU", Parsed(" k7q2-mu ").Text);
            Assert.Equal("K7Q2MU", Parsed("K7-Q2 MU").Text);
        }

        /// <summary>A code copied from a formatted invitation: an en dash, a no-break hyphen, a no-break space, a tab, a line end, a zero-width space and a soft hyphen.</summary>
        [Theory]
        [InlineData("K7Q2\u2013MU")]
        [InlineData("K7Q2\u2011MU")]
        [InlineData("K7Q2\u00A0MU")]
        [InlineData("K7Q2MU\t")]
        [InlineData("K7Q2MU\r\n")]
        [InlineData("\u200BK7Q2MU")]
        [InlineData("K7Q\u00AD2MU")]
        public void A_code_pasted_with_other_spaces_dashes_or_invisible_characters_parses(string pasted)
        {
            Assert.Equal("K7Q2MU", Parsed(pasted).Text);
        }

        [Theory]
        [InlineData("K7Q2.MU")]
        [InlineData("K7Q2_MU")]
        [InlineData("K7Q2/MU")]
        public void Other_punctuation_inside_a_code_is_not_taken_out(string typed)
        {
            Assert.False(TesterCode.Parse(typed).HasValue);
        }

        [Fact]
        public void The_first_character_s_place_picks_the_form()
        {
            // 2 is in place 0 and K in place 17.
            Assert.Equal(TestForm.A, Parsed("23456B").Form);
            Assert.Equal(TestForm.B, Parsed("K7Q2MU").Form);
            Assert.All(TesterCode.Alphabet.Select((first, place) => (first, place)), pair =>
            {
                string payload = pair.first + "2222";
                TesterCode code = Parsed(payload + TesterCode.CheckCharacterOf(payload));
                Assert.Equal(pair.place % 2 == 0 ? TestForm.A : TestForm.B, code.Form);
            });
        }

        [Fact]
        public void Every_one_character_slip_and_every_swap_of_two_different_neighbours_is_caught()
        {
            foreach (string code in new[] { "23456B", "K7Q2MU", "ZZZZZ" + TesterCode.CheckCharacterOf("ZZZZZ") })
            {
                for (int position = 0; position < TesterCode.Length; position++)
                {
                    foreach (char other in TesterCode.Alphabet.Where(character => character != code[position]))
                    {
                        string slipped = code.Substring(0, position) + other + code.Substring(position + 1);
                        Assert.False(TesterCode.Parse(slipped).HasValue, slipped + " should not parse");
                    }

                    if (position + 1 < TesterCode.Length && code[position] != code[position + 1])
                    {
                        string swapped = code.Substring(0, position) + code[position + 1] + code[position] + code.Substring(position + 2);
                        Assert.False(TesterCode.Parse(swapped).HasValue, swapped + " should not parse");
                    }
                }
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData("K7Q2M")]
        [InlineData("K7Q2MUU")]
        [InlineData("K7Q2M0")]
        [InlineData("O7Q2MU")]
        [InlineData("I7Q2MU")]
        [InlineData("L7Q2MU")]
        [InlineData("K7Q2M!")]
        [InlineData("K7Q2_MU")]
        public void Text_that_is_not_six_characters_of_the_alphabet_with_its_check_is_no_code(string typed)
        {
            Assert.False(TesterCode.Parse(typed).HasValue);
        }

        [Fact]
        public void The_check_character_takes_a_payload_of_five_characters_of_the_alphabet()
        {
            Assert.Throws<ArgumentException>("payload", () => TesterCode.CheckCharacterOf("K7Q2"));
            Assert.Throws<ArgumentException>("payload", () => TesterCode.CheckCharacterOf("K7Q2MU"));
            Assert.Throws<ArgumentException>("payload", () => TesterCode.CheckCharacterOf("K7Q20"));
        }

        [Fact]
        public void Codes_are_equal_by_their_text()
        {
            Assert.Equal(Parsed("K7Q2MU"), Parsed("k7q2-mu"));
            Assert.NotEqual(Parsed("K7Q2MU"), Parsed("23456B"));
            Assert.Equal(Parsed("K7Q2MU").GetHashCode(), Parsed("k7q2mu").GetHashCode());
            Assert.Equal("K7Q2MU", Parsed("k7q2mu").ToString());
        }

        private static TesterCode Parsed(string typed) =>
            TesterCode.Parse(typed).TryGet(out TesterCode? code) ? code : throw new Xunit.Sdk.XunitException(typed + " does not parse.");
    }
}
