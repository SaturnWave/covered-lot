using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The words of the players' names (Q101): how many each list holds, which the release makes final, as another length
    /// gives every player another name; no word twice, in one list or across both, so that no name reads "Amber Amber"; each
    /// word a capital and small letters, short enough for the league's row; every name within the text rules; and the word
    /// of a number, which goes round past a list's end.
    /// </summary>
    public sealed class NameWordsTests
    {
        /// <summary>The longest word there is room for: the widest pairs still stand in a phone's row, drawn a little smaller beside a wide tag.</summary>
        private const int MostLetters = 8;

        private static readonly IReadOnlyList<string> First = NameWords.First.ToList();
        private static readonly IReadOnlyList<string> Second = NameWords.Second.ToList();

        [Fact]
        public void The_lists_hold_220_and_212_words_and_none_twice()
        {
            Assert.Equal(220, First.Count);
            Assert.Equal(212, Second.Count);
            Assert.Empty(First.Concat(Second).GroupBy(word => word, StringComparer.OrdinalIgnoreCase).Where(same => same.Count() > 1).Select(same => same.Key));
        }

        [Fact]
        public void Each_word_is_a_capital_and_small_letters_and_at_most_eight_of_them()
        {
            Assert.All(First.Concat(Second), word =>
            {
                Assert.InRange(word.Length, 3, MostLetters);
                Assert.InRange(word[0], 'A', 'Z');
                Assert.All(word.Skip(1), letter => Assert.InRange(letter, 'a', 'z'));
            });
        }

        [Fact]
        public void Every_name_keeps_the_text_rules_across_its_two_words_too()
        {
            // A banned word could only hide in one word or across the space, and none of them holds a space.
            Assert.All(TextRules.BannedWords, banned => Assert.DoesNotContain(' ', banned));
            Assert.All(First.Concat(Second), word => Assert.Empty(CopyRules.BrokenBy(word)));
        }

        [Fact]
        public void A_name_is_the_word_of_each_number_and_goes_round_past_a_lists_end()
        {
            Assert.Equal(First[0] + " " + Second[0], Copy.NameOf(new LeagueName(0, 0)));
            Assert.Equal(First[219] + " " + Second[211], Copy.NameOf(new LeagueName(219, 211)));
            Assert.Equal(First[0] + " " + Second[0], Copy.NameOf(new LeagueName(220, 212)));
            Assert.Equal(
                First[(LeagueName.NumberCount - 1) % 220] + " " + Second[(LeagueName.NumberCount - 1) % 212],
                Copy.NameOf(new LeagueName(LeagueName.NumberCount - 1, LeagueName.NumberCount - 1)));
        }
    }
}
