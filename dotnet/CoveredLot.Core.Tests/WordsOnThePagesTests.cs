using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// That a player who reads another language finds no English left on a page: the copy speaks a language here whose every
    /// letter is a wide one, so that a word with a plain letter did not come from the copy's texts, or was kept from a time when
    /// the game spoke English.
    /// </summary>
    [Collection(SpokenWords.Name)]
    public sealed class WordsOnThePagesTests
    {
        /// <summary>What reads alike in every language: the game's name, the names and licences of the credits, and each language's own name.</summary>
        private static readonly string[] Alike =
            new[] { "COVERED", "SATURNWAVE", "Archivo Project Authors", "SIL Open Font License 1.1", "Lucide", "ISC License", LanguagesPicture.Of(LanguageRules.All, Language.English).Spoken }
                .Concat(LanguageRules.All.Select(LanguageRules.OwnNameOf))
                .ToArray();

        /// <summary>The words of the players' names, which every phone looks up by their numbers.</summary>
        private static readonly HashSet<string> OfNames = new(NameWords.First.Concat(NameWords.Second), StringComparer.OrdinalIgnoreCase);

        /// <summary>The code of the currency in the shop's samples with long prices, which the store writes, whatever the language.</summary>
        private const string CurrencyOfTheStore = "IDR";

        private static readonly Regex PlainWord = new("[A-Za-z]{2,}", RegexOptions.CultureInvariant);

        [Fact]
        public void Every_word_of_a_page_is_the_language_s_own()
        {
            // Read once in English, so that what a picture might keep of it is there to be found.
            _ = PlainWords();

            SpokenWords.Speaking(new WideLetters(), () =>
            {
                string[] plain = PlainWords();

                Assert.True(plain.Length == 0, string.Join("\n", plain));
            });
        }

        private static string[] PlainWords() => SamplePages.All()
            .SelectMany(page => PictureStrings.Of(page.Picture).Except(Alike).Where(HasAPlainWord).Select(text => text + " | " + page.Picture.GetType().Name + " | " + page.Sample))
            .Distinct()
            .ToArray();

        /// <summary>Whether a word of two plain letters or more stands in it that is neither of a player's name nor of a code or a price.</summary>
        private static bool HasAPlainWord(string text) => PlainWord.Matches(text)
            .Any(word => !OfNames.Contains(word.Value) && !IsOfACode(word.Value) && word.Value != CurrencyOfTheStore);

        private static bool IsOfACode(string word) => word.All(letter => FriendCode.Alphabet.Contains(letter, StringComparison.Ordinal));

        /// <summary>The English in letters twice as wide, each of which has its capital: U+FF21 for A, U+FF41 for a.</summary>
        private sealed class WideLetters : IWords
        {
            private const int Wider = '\uFF21' - 'A';

            public Language Language => Language.English;

            public string TextOf(string key, string english) =>
                string.Concat(english.Select(letter => char.IsAsciiLetter(letter) ? (char)(letter + Wider) : letter));
        }
    }
}
