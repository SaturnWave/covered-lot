using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Languages;

namespace CoveredLot.Words
{
    /// <summary>A text of the game as the translator into one language meets it.</summary>
    /// <param name="Page">The page of the game it is on.</param>
    /// <param name="Text">The text.</param>
    /// <param name="Note">What it is for.</param>
    /// <param name="LongestLine">How many characters a line of it may have (<see cref="LineRoom"/>).</param>
    public sealed record WordListRow(string Page, SaidText Text, string Note, int LongestLine);

    /// <summary>The texts a language needs, in the order of their notes, page by page, each with what its translator has to know.</summary>
    public static class WordList
    {
        /// <exception cref="NotesRefusedException">A text has no note, or a note no text.</exception>
        public static IReadOnlyList<WordListRow> For(Language language, IReadOnlyList<TextNote> notes, IReadOnlyList<SaidText> texts)
        {
            ILookup<string, SaidText> byProperty = texts.ToLookup(text => text.Property, StringComparer.Ordinal);
            var noted = new HashSet<string>(notes.Select(note => note.Key), StringComparer.Ordinal);
            List<string> problems = byProperty.Where(said => !noted.Contains(said.Key)).Select(said => "the text " + said.Key + " has no note")
                .Concat(notes.Where(note => !byProperty.Contains(note.Key)).Select(note => "the note of " + note.Key + " has no text"))
                .ToList();
            if (problems.Count > 0)
            {
                throw new NotesRefusedException(problems);
            }

            return notes
                .SelectMany(note => byProperty[note.Key]
                    .Where(text => NeededTexts.Needs(language, text.Key))
                    .Select(text => new WordListRow(note.Page, text, note.Note, LineRoom.For(language, text))))
                .ToList();
        }
    }
}
