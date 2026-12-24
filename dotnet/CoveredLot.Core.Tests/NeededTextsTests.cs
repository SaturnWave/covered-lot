using System.Linq;
using CoveredLot.Core.Languages;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>That a language's table is asked for the forms its language has, and for no others.</summary>
    public sealed class NeededTextsTests
    {
        [Fact]
        public void Every_language_says_a_text_without_forms_the_rest_of_a_count_or_of_the_places_and_a_sentence_about_a_colour() =>
            Assert.All(LanguageRules.All, language => Assert.All(
                new[] { "Play", "BaysFree.other", "PlaceEnd.other", "CoverLifted.red", "TouchesTitle.red.other" },
                key => Assert.True(NeededTexts.Needs(language, key), language + " needs " + key)));

        [Theory]
        [InlineData("BaysFree.one")]
        [InlineData("TouchesTitle.red.one")]
        public void Only_Japanese_and_Korean_have_no_form_of_their_own_for_one(string key) =>
            Assert.Equal(new[] { Language.Japanese, Language.Korean }, LanguageRules.All.Where(language => !NeededTexts.Needs(language, key)));

        [Theory]
        [InlineData("PlaceEnd.first", new[] { Language.English, Language.French })]
        [InlineData("PlaceEnd.second", new[] { Language.English })]
        [InlineData("PlaceEnd.third", new[] { Language.English })]
        public void The_first_places_end_in_a_way_of_their_own_in_these_languages(string key, Language[] languages) =>
            Assert.Equal(languages, LanguageRules.All.Where(language => NeededTexts.Needs(language, key)));
    }
}
