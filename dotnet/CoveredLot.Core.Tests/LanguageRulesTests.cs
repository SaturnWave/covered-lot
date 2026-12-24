using System.Linq;
using CoveredLot.Core.Languages;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the game knows of each language besides its words (LanguageRules): the tag it is kept by, its own name, and which
    /// of them a phone set to another language's tag reads. How each counts and sets its numbers: <see cref="WordsTests"/>.
    /// </summary>
    public sealed class LanguageRulesTests
    {
        [Fact]
        public void Each_language_is_found_by_its_own_tag()
        {
            Assert.Equal(new[] { "en", "fr", "de", "it", "es", "pt-BR", "ja", "ko" }, LanguageRules.All.Select(LanguageRules.TagOf));
            Assert.All(LanguageRules.All, language => Assert.Equal(Option.Some(language), LanguageRules.Of(LanguageRules.TagOf(language))));
        }

        [Theory]
        [InlineData("")]
        [InlineData("EN")]
        [InlineData("pt")]
        [InlineData("fr-FR")]
        [InlineData("tr")]
        public void No_other_tag_is_kept_for_a_language(string tag) => Assert.False(LanguageRules.Of(tag).HasValue);

        [Theory]
        [InlineData("en-GB", Language.English)]
        [InlineData("fr-CA", Language.French)]
        [InlineData("DE-at", Language.German)]
        [InlineData("it-IT", Language.Italian)]
        [InlineData("es-419", Language.Spanish)]
        [InlineData("pt-PT", Language.BrazilianPortuguese)]
        [InlineData("pt", Language.BrazilianPortuguese)]
        [InlineData("ja-JP", Language.Japanese)]
        [InlineData("ko-Kore-KR", Language.Korean)]
        public void A_phone_reads_the_language_whose_first_part_its_own_tag_has(string phone, Language language) =>
            Assert.Equal(Option.Some(language), LanguageRules.ForAPhoneSetTo(phone));

        [Theory]
        [InlineData("")]
        [InlineData("tr-TR")]
        [InlineData("sv-SE")]
        [InlineData("fra")]
        [InlineData("-fr")]
        public void A_phone_set_to_a_language_the_game_does_not_speak_finds_none(string phone) =>
            Assert.False(LanguageRules.ForAPhoneSetTo(phone).HasValue);

        [Fact]
        public void Each_language_is_listed_by_the_name_its_speakers_give_it()
        {
            Assert.Equal(
                new[] { "English", "Fran\u00E7ais", "Deutsch", "Italiano", "Espa\u00F1ol", "Portugu\u00EAs (Brasil)", "\u65E5\u672C\u8A9E", "\uD55C\uAD6D\uC5B4" },
                LanguageRules.All.Select(LanguageRules.OwnNameOf));
        }
    }
}
