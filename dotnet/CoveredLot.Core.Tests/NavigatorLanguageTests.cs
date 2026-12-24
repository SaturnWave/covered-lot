using System.Linq;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The settings' choice of the language (NavigatorLanguage): none while the game speaks English alone, and otherwise each
    /// language by its own name, the spoken one marked, which the copy speaks from the choice on.
    /// </summary>
    [Collection(SpokenWords.Name)]
    public sealed class NavigatorLanguageTests
    {
        [Fact]
        public void While_the_game_speaks_English_alone_there_is_nothing_to_choose()
        {
            Assert.False(SamplePlayers.With(DailySample.NotPlayed, DuelSample.Page).Languages.HasValue);
            Assert.False(PlayerOver(HeldWords.Of()).Languages.HasValue);
        }

        [Fact]
        public void The_languages_stand_by_their_own_names_with_the_spoken_one_marked()
        {
            LanguagesPicture page = PageOf(PlayerOver(HeldWords.Of(Language.French, Language.BrazilianPortuguese)));

            Assert.Equal(new[] { "English", "Fran\u00E7ais", "Portugu\u00EAs (Brasil)" }, page.Rows.Select(row => row.Name));
            Assert.Equal(new[] { true, false, false }, page.Rows.Select(row => row.IsSpoken));
            Assert.Equal(("LANGUAGE", "ENGLISH"), (page.Heading, page.Spoken));
            Assert.Equal("PORTUGU\u00CAS", LanguagesPicture.Of(LanguageRules.All, Language.BrazilianPortuguese).Spoken);
        }

        [Fact]
        public void From_the_choice_on_the_copy_speaks_the_language() => SpokenWords.Speaking(EnglishWords.Instance, () =>
        {
            Navigator navigator = PlayerOver(new HeldWords(SpokenWords.TableOf(Language.French, ("LanguageHead", "LANGUE"))));

            navigator.Speak(Language.French);
            LanguagesPicture inFrench = PageOf(navigator);
            string notTranslated = Copy.SettingsHeading;
            navigator.Speak(Language.English);

            Assert.Equal(("LANGUE", "FRAN\u00C7AIS"), (inFrench.Heading, inFrench.Spoken));
            Assert.Equal(new[] { false, true }, inFrench.Rows.Select(row => row.IsSpoken));
            Assert.Equal("Settings", notTranslated);
            Assert.Equal(("LANGUAGE", Language.English), (PageOf(navigator).Heading, Copy.Language));
        });

        private static Navigator PlayerOver(HeldWords words) =>
            SamplePlayers.Over(DailySamples.Save, Desks.None.With(new LanguageDesk(new MemoryLanguageBooks(), words, Option.None<Language>())));

        private static LanguagesPicture PageOf(Navigator navigator) =>
            navigator.Languages.TryGet(out LanguagesPicture? page) ? page : throw new XunitException("There is no language to choose.");
    }
}
