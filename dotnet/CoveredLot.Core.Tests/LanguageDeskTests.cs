using System;
using System.Linq;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Which language the game speaks (LanguageDesk): the player's choice before their phone's, and English where the build holds
    /// no words of it.
    /// </summary>
    public sealed class LanguageDeskTests
    {
        private static readonly HeldWords FrenchAndKorean = HeldWords.Of(Language.Korean, Language.French);

        [Theory]
        [InlineData(Language.French, Language.French)]
        [InlineData(Language.English, Language.English)]
        [InlineData(Language.German, Language.English)]
        public void Until_the_player_chooses_the_game_speaks_their_phone_s_language_where_it_can(Language phone, Language spoken)
        {
            var books = new MemoryLanguageBooks();

            Assert.Equal(spoken, new LanguageDesk(books, FrenchAndKorean, Option.Some(phone)).Words.Language);
            Assert.Empty(books.Written);
        }

        [Fact]
        public void On_a_phone_set_to_a_language_the_game_does_not_know_it_speaks_English() =>
            Assert.Equal(Language.English, new LanguageDesk(new MemoryLanguageBooks(), FrenchAndKorean, Option.None<Language>()).Words.Language);

        [Theory]
        [InlineData(Language.Korean)]
        [InlineData(Language.English)]
        public void What_the_player_chooses_counts_at_once_and_at_every_start_after_it(Language chosen)
        {
            var books = new MemoryLanguageBooks();
            var desk = new LanguageDesk(books, FrenchAndKorean, Option.Some(Language.French));

            desk.Choose(chosen);

            Assert.Equal(chosen, desk.Words.Language);
            Assert.Equal(chosen, Assert.Single(books.Written).Chosen);
            Assert.Equal(chosen, new LanguageDesk(books, FrenchAndKorean, Option.Some(Language.French)).Words.Language);
        }

        [Fact]
        public void A_choice_whose_words_the_build_does_not_hold_reads_English_and_stays_kept()
        {
            MemoryLanguageBooks books = MemoryLanguageBooks.With(Language.German);

            Assert.Equal(Language.English, new LanguageDesk(books, FrenchAndKorean, Option.Some(Language.French)).Words.Language);
            Assert.Empty(books.Written);
        }

        [Fact]
        public void It_offers_English_and_the_languages_whose_words_it_has_in_the_settings_order()
        {
            Assert.Equal(new[] { Language.English, Language.French, Language.Korean }, DeskOver(FrenchAndKorean).Offered);
            Assert.Equal(Language.English, Assert.Single(DeskOver(HeldWords.Of()).Offered));
            Assert.Equal(LanguageRules.All, DeskOver(HeldWords.Of(LanguageRules.All.Skip(1).ToArray())).Offered);
        }

        [Fact]
        public void A_language_it_does_not_offer_can_t_be_chosen()
        {
            var books = new MemoryLanguageBooks();
            var desk = new LanguageDesk(books, FrenchAndKorean, Option.None<Language>());

            Assert.Throws<ArgumentOutOfRangeException>(() => desk.Choose(Language.German));
            Assert.Empty(books.Written);
        }

        private static LanguageDesk DeskOver(HeldWords words) => new(new MemoryLanguageBooks(), words, Option.None<Language>());
    }
}
