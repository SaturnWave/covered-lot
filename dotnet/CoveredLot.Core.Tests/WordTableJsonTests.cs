using System.Linq;
using CoveredLot.Core.Languages;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A language's words as their file (WordTableJson), format 1: a table is written and read back to the same, and a file
    /// with a fault names each one's place, so that a slip of the pen among a translator's texts never reaches a player.
    /// </summary>
    public sealed class WordTableJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-words\",\"formatVersion\":1,\"language\":\"fr\",\"texts\":[";
        private const string Foot = "]}";

        [Fact]
        public void A_table_is_read_back_as_it_was_written()
        {
            var table = new WordTable(Language.BrazilianPortuguese, ReadOnlyArray.Of(
                new TranslatedText("LevelOfAll", "Level {0} of {1}", "{1} n\u00EDveis, este \u00E9 o {0}"),
                new TranslatedText("DeleteForGoodLines", "Delete it\nfor good?", "Apagar\nde vez?"),
                new TranslatedText("BaysFree.one", "1 bay free", "{0} vaga livre")));

            WordTable read = Assert.IsType<FileLoadResult<WordTable>.Loaded>(WordTableJson.Read(WordTableJson.Write(table))).Value;

            Assert.Equal(Language.BrazilianPortuguese, read.Language);
            Assert.Equal(table.Texts.Select(Whole), read.Texts.Select(Whole));
            Assert.Equal("Apagar\nde vez?", read.TextOf("DeleteForGoodLines", "Delete it\nfor good?"));
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-save\",\"formatVersion\":1,\"language\":\"fr\",\"texts\":[]}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-words\",\"formatVersion\":2,\"language\":\"fr\",\"texts\":[]}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-words\",\"formatVersion\":1,\"texts\":[]}", "$.language")]
        [InlineData("{\"format\":\"covered-lot-words\",\"formatVersion\":1,\"language\":\"fr-FR\",\"texts\":[]}", "$.language")]
        [InlineData("{\"format\":\"covered-lot-words\",\"formatVersion\":1,\"language\":\"fr\"}", "$.texts")]
        [InlineData("{\"format\":\"covered-lot-words\",\"formatVersion\":1,\"language\":\"fr\",\"texts\":[],\"by\":\"me\"}", "$.by")]
        [InlineData(Head + "3" + Foot, "$.texts[0]")]
        [InlineData(Head + "{\"english\":\"Home\",\"text\":\"Accueil\"}" + Foot, "$.texts[0].key")]
        [InlineData(Head + "{\"key\":\"Home\",\"text\":\"Accueil\"}" + Foot, "$.texts[0].english")]
        [InlineData(Head + "{\"key\":\"Home\",\"english\":\"Home\"}" + Foot, "$.texts[0].text")]
        [InlineData(Head + "{\"key\":\"Home\",\"english\":\"Home\",\"text\":\"Accueil\",\"note\":\"\"}" + Foot, "$.texts[0].note")]
        public void A_file_with_a_fault_is_no_table_and_names_its_place(string text, string path)
        {
            FileLoadResult<WordTable>.Invalid invalid = Assert.IsType<FileLoadResult<WordTable>.Invalid>(WordTableJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        [Fact]
        public void A_key_stands_in_a_table_once()
        {
            string home = "{\"key\":\"Home\",\"english\":\"Home\",\"text\":\"Accueil\"}";

            Assert.Equal("$.texts[1].key", FaultIn(Head + home + "," + home + Foot));
        }

        [Theory]
        [InlineData("LevelOfAll", "Level {0} of {1}", "Niveau {0}")]
        [InlineData("Home", "Home", "Accueil {0}")]
        [InlineData("BaysFree.other", "{0} bays free", "places libres")]
        [InlineData("DaysLeft.one", "{0} day of {1}", "un jour")]
        [InlineData("DeleteForGoodLines", "Delete it\nfor good?", "Tout supprimer ?")]
        [InlineData("Home", "Home", "Page\nd'accueil")]
        public void A_text_with_other_places_or_another_number_of_lines_than_its_English_is_refused(string key, string english, string text) =>
            Assert.Equal("$.texts[0].text", FaultIn(TableOf(key, english, text)));

        [Theory]
        [InlineData("BaysFree.one", "1 bay free", "{0} place libre")]
        [InlineData("DaysLeft.one", "{0} day of {1}", "un jour sur {1}")]
        [InlineData("LevelOfAll", "Level {0} of {1}", "Sur {1} niveaux, le {0}, oui, le {0}")]
        public void A_text_may_set_its_places_in_another_order_and_the_form_for_one_may_spell_its_count(string key, string english, string text) =>
            Assert.IsType<FileLoadResult<WordTable>.Loaded>(WordTableJson.Read(TableOf(key, english, text)));

        private static string TableOf(string key, string english, string text) =>
            WordTableJson.Write(new WordTable(Language.French, ReadOnlyArray.Of(new TranslatedText(key, english, text))));

        /// <summary>The place of the file's one fault.</summary>
        private static string FaultIn(string file) =>
            Assert.Single(Assert.IsType<FileLoadResult<WordTable>.Invalid>(WordTableJson.Read(file)).Problems).Path;

        private static string Whole(TranslatedText text) => text.Key + " | " + text.English + " | " + text.Text;
    }
}
