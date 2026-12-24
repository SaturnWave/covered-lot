using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Tests.Support;
using CoveredLot.Words;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The list of the game's texts for their translators (dotnet/CoveredLot.Words): each text has its note in
    /// tools/words/notes.txt, so none comes into the game without one; and the list says how long a line may be, and leaves out
    /// the forms a language does not have.
    /// </summary>
    [Collection(SpokenWords.Name)]
    public sealed class WordListTests
    {
        private static IReadOnlyList<TextNote> Notes { get; } = TextNotes.Read(File.ReadAllText(Path.Combine(RepositoryLayout.Root, "tools", "words", "notes.txt")));

        private static IReadOnlyList<WordListRow> RowsFor(Language language) => WordList.For(language, Notes, SaidTexts.All());

        [Fact]
        public void Every_text_has_a_note_and_stands_in_the_list_once() =>
            Assert.Equal(SpokenWords.Entries().Keys, RowsFor(Language.English).Select(row => row.Text.Key).OrderBy(key => key, StringComparer.Ordinal));

        [Fact]
        public void A_language_s_list_leaves_out_the_forms_it_does_not_have()
        {
            string[] english = RowsFor(Language.English).Select(row => row.Text.Key).ToArray();

            Assert.Equal(new[] { "PlaceEnd.second", "PlaceEnd.third" }, english.Except(RowsFor(Language.French).Select(row => row.Text.Key)));
            Assert.All(english.Except(RowsFor(Language.Korean).Select(row => row.Text.Key)), key => Assert.Matches(@"\.(?:one|first|second|third)$", key));
        }

        /// <summary>A note is read beside its text in a table, by people who know neither the code nor the plan.</summary>
        [Fact]
        public void The_notes_are_whole_sentences_in_plain_letters_without_the_plan_s_own_words()
        {
            string[] faults = Notes
                .Where(note => !TextRules.IsPrintableAscii(note.Note) || !(note.Note.TrimEnd('"')[^1] is '.' or '!' or '?') || note.Note.Contains("docs/", StringComparison.Ordinal)
                    || note.Note.Contains("cref", StringComparison.Ordinal))
                .Select(note => note.Key + ": " + note.Note)
                .ToArray();

            Assert.True(faults.Length == 0, string.Join("\n", faults));
        }

        /// <summary>A line may be as long as the longer words the screens are tried with, which have three letters more or a third; one of wide signs half as long.</summary>
        [Theory]
        [InlineData("PlateKicker", Language.German, 8)]
        [InlineData("PlateKicker", Language.Japanese, 4)]
        [InlineData("StarterPackLines", Language.German, 10)]
        [InlineData("StarterPackLines", Language.Korean, 5)]
        [InlineData("TwiceAsFast", Language.Spanish, 3)]
        public void A_row_says_how_long_a_line_may_be(string key, Language language, int longest) =>
            Assert.Equal(longest, RowsFor(language).Single(row => row.Text.Key == key).LongestLine);

        [Fact]
        public void The_lists_JSON_has_a_part_for_each_language_with_its_texts()
        {
            using JsonDocument lists = JsonDocument.Parse(WordListJson.Write(Notes, SaidTexts.All()));
            JsonElement french = lists.RootElement[0];
            JsonElement first = french.GetProperty("texts")[0];

            Assert.Equal(new[] { "fr", "de", "it", "es", "pt-BR", "ja", "ko" }, lists.RootElement.EnumerateArray().Select(language => language.GetProperty("tag").GetString()));
            Assert.Equal(LanguageRules.OwnNameOf(Language.French), french.GetProperty("name").GetString());
            Assert.Equal(RowsFor(Language.French).Count, french.GetProperty("texts").GetArrayLength());
            Assert.Equal(("Everywhere", "Back", "Back"), (first.GetProperty("page").GetString(), first.GetProperty("key").GetString(), first.GetProperty("english").GetString()));
            Assert.Equal(7, first.GetProperty("longestLine").GetInt32());
        }

        [Fact]
        public void A_text_without_a_note_and_a_note_without_a_text_are_both_told()
        {
            var notes = new[] { new TextNote("Home", "Play", "A note."), new TextNote("Home", "Gone", "A note.") };
            var texts = new[] { new SaidText("Play", "Play", "Play"), new SaidText("New", "New.one", "1 new"), new SaidText("New", "New.other", "{0} new") };

            NotesRefusedException refused = Assert.Throws<NotesRefusedException>(() => WordList.For(Language.French, notes, texts));

            Assert.Equal(new[] { "the text New has no note", "the note of Gone has no text" }, refused.Problems);
        }

        [Fact]
        public void Notes_that_do_not_read_are_told_line_by_line()
        {
            NotesRefusedException refused = Assert.Throws<NotesRefusedException>(() =>
                TextNotes.Read("# A comment.\nPlay: Before any page.\n\n[Home]\nPlay: A note.\nPlay: Another.\nplay: Not a key.\nBack:\n"));

            Assert.Equal(
                new[]
                {
                    "line 2 is no page and no note of a new text: Play: Before any page.",
                    "line 6 is no page and no note of a new text: Play: Another.",
                    "line 7 is no page and no note of a new text: play: Not a key.",
                    "line 8 is no page and no note of a new text: Back:",
                },
                refused.Problems);
        }
    }
}
