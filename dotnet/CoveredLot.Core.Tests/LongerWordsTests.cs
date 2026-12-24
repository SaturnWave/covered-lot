using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The made-up language that shows what of the print does not fit (LongerWords): each line longer by a third, its vowels
    /// accented, and everything the game puts in where it was, so that its table would be read as a real language's.
    /// </summary>
    [Collection(SpokenWords.Name)]
    public sealed class LongerWordsTests
    {
        [Theory]
        [InlineData("LEVEL", "L\u00C9EEV\u00C9EL")]
        [InlineData("ON", "\u00D6OON")]
        [InlineData("3RD", "3RD\u00C9")]
        [InlineData("{0}%", "{0}%")]
        [InlineData("Level {0} of {1}", "L\u00E9ev\u00E9el {0} \u00F6of {1}")]
        [InlineData("Delete it\nfor good?", "D\u00E9el\u00E9et\u00E9e \u00EFt\nf\u00F6or g\u00F6o\u00F6od?")]
        public void Each_line_is_its_English_with_more_and_accented_vowels(string english, string longer) =>
            Assert.Equal(longer, LongerWords.Instance.TextOf("AnyKey", english));

        [Theory]
        [InlineData("PlaceEnd.other", "TH", "TH")]
        [InlineData("MondayInShort", "MON", "M\u00D6N")]
        [InlineData("DuelTo", "TO", "T\u00D6O")]
        [InlineData("LeagueTitle", "LEAGUE", "L\u00C9\u00C4G\u00DC\u00C9")]
        [InlineData("InsightCaption", "INSIGHT", "\u00CFINS\u00CFGHT")]
        [InlineData("RewindWord", "REWIND", "R\u00C9EW\u00CFIND")]
        [InlineData("StillCoveredCaption", "STILL COVERED", "ST\u00CFILL C\u00D6V\u00C9R\u00C9D")]
        public void A_line_in_a_narrow_place_grows_no_longer_than_it_has_room_for(string key, string english, string longer)
        {
            Assert.Equal(english, SpokenWords.Entries()[key]);
            Assert.Equal(longer, LongerWords.Instance.TextOf(key, english));
        }

        [Fact]
        public void Its_words_make_a_table_as_a_translator_s_do()
        {
            IReadOnlyDictionary<string, string> entries = SpokenWords.Entries();
            var table = new WordTable(LongerWords.Instance.Language, ReadOnlyArray.CopyOf(entries.Select(entry =>
                new TranslatedText(entry.Key, entry.Value, LongerWords.Instance.TextOf(entry.Key, entry.Value)))));

            WordTable read = Assert.IsType<FileLoadResult<WordTable>.Loaded>(WordTableJson.Read(WordTableJson.Write(table))).Value;

            Assert.Equal(entries.Count, read.Texts.Count);
            Assert.All(entries.Where(entry => entry.Value.Count(char.IsAsciiLetter) > 3), entry =>
                Assert.NotEqual(entry.Value, LongerWords.Instance.TextOf(entry.Key, entry.Value)));
        }

        [Fact]
        public void The_game_speaks_it_as_any_other() => SpokenWords.Speaking(LongerWords.Instance, () =>
        {
            Assert.Equal("H\u00D6OOM\u00C9E", Copy.Caps(Copy.Home));
            Assert.Equal("L\u00E9ev\u00E9el 12 \u00F6of 91", Copy.HomeLine(new LevelNumber(12), 91));
        });
    }
}
