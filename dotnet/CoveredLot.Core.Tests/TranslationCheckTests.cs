using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Tests.Support;
using CoveredLot.Words;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>What a translator gives back becomes the game's table only when it is whole and sound (dotnet/CoveredLot.Words).</summary>
    [Collection(SpokenWords.Name)]
    public sealed class TranslationCheckTests
    {
        private static readonly IReadOnlyList<SaidText> Said = new[]
        {
            new SaidText("Play", "Play", "PLAY"),
            new SaidText("BaysFree", "BaysFree.one", "1 bay free"),
            new SaidText("BaysFree", "BaysFree.other", "{0} bays free"),
            new SaidText("Pack", "Pack", "STARTER\nPACK"),
        };

        [Fact]
        public void A_whole_translation_is_the_table_the_game_reads()
        {
            WordTable table = TranslationCheck.TableOf(French(("Play", "JOUER"), ("BaysFree.one", "une place libre"), ("BaysFree.other", "{0} places libres"), ("Pack", "PACK DE\nD\u00C9PART")), Said);

            WordTable read = Assert.IsType<FileLoadResult<WordTable>.Loaded>(WordTableJson.Read(WordTableJson.Write(table))).Value;
            Assert.Equal(Language.French, read.Language);
            Assert.Equal("JOUER", read.TextOf("Play", "PLAY"));
        }

        /// <summary>Korean has one form for every number, so nobody is asked for another, and one that is there is told.</summary>
        [Fact]
        public void A_form_the_language_does_not_have_is_neither_missed_nor_taken()
        {
            var whole = new Translation(Language.Korean, new[] { Row("Play", "\uC2DC\uC791"), Row("BaysFree.other", "{0}"), Row("Pack", "\uC2DC\uC791\n\uD329"), Row("BaysFree.one", string.Empty) });
            Translation withAFormTooMany = whole with { Texts = whole.Texts.Append(Row("BaysFree.one", "1")).ToList() };

            Assert.Equal(3, TranslationCheck.TableOf(whole, Said).Texts.Count);
            Assert.Equal(new[] { "BaysFree.one is no text this language needs" }, ProblemsOf(withAFormTooMany));
        }

        [Fact]
        public void Each_text_that_is_missing_doubled_or_not_sound_is_told_by_its_key()
        {
            var translation = new Translation(Language.French, new[]
            {
                Row("Play", "JOUER"),
                Row("Play", "JOUER"),
                Row("BaysFree.one", "une place libre"),
                Row("BaysFree.other", "places libres"),
                Row("Pack", "PACK DE D\u00C9PART"),
                new TranslatedText("Gone", "GONE", "PARTI"),
            });

            Assert.Equal(
                new[]
                {
                    "Play is there twice",
                    "BaysFree.other has other places than its English",
                    "Pack has another number of lines than its English",
                    "Gone is no text this language needs",
                },
                ProblemsOf(translation));
            Assert.Equal(new[] { "Play has no text", "BaysFree.one has no text", "BaysFree.other has no text" }, ProblemsOf(French(("Pack", "PACK DE\nD\u00C9PART"))));
        }

        /// <summary>The English may change while a translator works.</summary>
        [Fact]
        public void A_text_made_from_other_English_is_told_with_both()
        {
            var translation = new Translation(Language.French, French(("BaysFree.one", "une place"), ("BaysFree.other", "{0} places"), ("Pack", "PACK DE\nD\u00C9PART")).Texts
                .Append(new TranslatedText("Play", "START", "D\u00C9MARRER")).ToList());

            Assert.Equal(new[] { "Play was made from other English: 'START', where the game says 'PLAY'" }, ProblemsOf(translation));
        }

        [Theory]
        [InlineData(Language.French, "au parking", "parking")]
        [InlineData(Language.French, "un jeu robuste", null)]
        [InlineData(Language.French, "un embouteillage", "embouteillage")]
        [InlineData(Language.German, "Verkehrsstau", "stau")]
        [InlineData(Language.German, "Staub im Park", null)]
        [InlineData(Language.German, "der Parkplatz", "Parkplatz")]
        [InlineData(Language.Italian, "Parcheggio", "Parchegg")]
        [InlineData(Language.Spanish, "un autob\u00FAs", "autob\u00FAs")]
        [InlineData(Language.BrazilianPortuguese, "Estacionamento", "Estaciona")]
        [InlineData(Language.Japanese, "\u99D0\u8ECA\u5834", "\u99D0\u8ECA")]
        [InlineData(Language.Korean, "\uC8FC\uCC28\uC7A5", "\uC8FC\uCC28")]
        public void The_words_the_game_keeps_out_are_found_in_every_language(Language language, string text, string? word) =>
            Assert.Equal(word == null ? Array.Empty<string>() : new[] { word }, WordsKeptOut.In(language, text));

        [Fact]
        public void Every_language_has_words_that_are_kept_out() =>
            Assert.All(LanguageRules.All, language => Assert.Equal(new[] { "tray" }, WordsKeptOut.In(language, "a tray")));

        /// <summary>Neither stops the table: the screens' own tests say whether a long line fits.</summary>
        [Fact]
        public void A_line_that_is_too_long_and_a_character_the_fonts_may_lack_are_worth_a_look()
        {
            WordTable table = TranslationCheck.TableOf(
                French(("Play", "D\u00C9MARRER"), ("BaysFree.one", "1 place"), ("BaysFree.other", "{0} \u0153ufs"), ("Pack", "PACK\nD\u00C9BUT")), Said);

            Assert.Equal(
                new[] { "Play has a line of 8 characters, where 7 fit: D\u00C9MARRER", "characters beyond ASCII and Latin-1, which the fonts must have: \u0153" },
                TranslationCheck.WorthALook(table));
        }

        [Fact]
        public void A_translation_is_read_from_what_the_workbook_s_reader_prints()
        {
            Translation read = Translation.Read("""{"language":"pt-BR","texts":[{"key":"Play","english":"PLAY","text":"JOGAR"}]}""");

            Assert.Equal(Language.BrazilianPortuguese, read.Language);
            Assert.Equal(("Play", "PLAY", "JOGAR"), (read.Texts[0].Key, read.Texts[0].English, read.Texts[0].Text));
            Assert.Equal(new[] { "'xx' is no language of the game" }, Assert.Throws<TranslationRefusedException>(() => Translation.Read("""{"language":"xx","texts":[]}""")).Problems);
            Assert.Throws<JsonException>(() => Translation.Read("null"));
        }

        /// <summary>The made-up longer language is a whole translation by its own rules, so every text of the game goes the way there and back.</summary>
        [Fact]
        public void Every_text_of_the_game_goes_through_the_check()
        {
            IReadOnlyList<SaidText> said = SaidTexts.All();
            IWords longer = Development.LongerWords.Instance;
            var translation = new Translation(Language.German, said.Where(text => NeededTexts.Needs(Language.German, text.Key))
                .Select(text => new TranslatedText(text.Key, text.English, longer.TextOf(text.Key, text.English))).ToList());

            WordTable table = TranslationCheck.TableOf(translation, said);

            Assert.Equal(translation.Texts.Count, table.Texts.Count);
            Assert.Empty(TranslationCheck.WorthALook(table));
        }

        private static Translation French(params (string Key, string Text)[] texts) => new(Language.French, texts.Select(text => Row(text.Key, text.Text)).ToList());

        private static TranslatedText Row(string key, string text) => new(key, Said.Single(said => said.Key == key).English, text);

        private static IReadOnlyList<string> ProblemsOf(Translation translation) =>
            Assert.Throws<TranslationRefusedException>(() => TranslationCheck.TableOf(translation, Said)).Problems;
    }
}
