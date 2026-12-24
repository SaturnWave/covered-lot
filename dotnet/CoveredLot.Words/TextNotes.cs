using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CoveredLot.Words
{
    /// <summary>What a text of the game is for, in a sentence or two for whoever translates it.</summary>
    /// <param name="Page">The page of the game the text is on.</param>
    /// <param name="Key">The text's key: the name of its property of the copy.</param>
    /// <param name="Note">What it is for, and what to look out for.</param>
    public sealed record TextNote(string Page, string Key, string Note);

    /// <summary>
    /// Reads tools/words/notes.txt: a page's name in brackets, under it a line for each of its texts, the key, a colon and the
    /// note, in the order the texts are met on it. Lines that begin with # are for the file's own readers.
    /// </summary>
    public static class TextNotes
    {
        private static readonly Regex Page = new(@"^\[(?<name>[^\]]+)\]$", RegexOptions.CultureInvariant);
        private static readonly Regex Line = new("^(?<key>[A-Z][A-Za-z0-9]*): (?<note>.*[^ ])$", RegexOptions.CultureInvariant);

        /// <exception cref="NotesRefusedException">A line is neither a page nor a note, stands before the first page, or has a key a second time.</exception>
        public static IReadOnlyList<TextNote> Read(string text)
        {
            var notes = new List<TextNote>();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var problems = new List<string>();
            string page = string.Empty;
            string[] lines = text.Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index];
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                if (Page.Match(line) is { Success: true } heading)
                {
                    page = heading.Groups["name"].Value;
                }
                else if (page.Length > 0 && Line.Match(line) is { Success: true } noted && keys.Add(noted.Groups["key"].Value))
                {
                    notes.Add(new TextNote(page, noted.Groups["key"].Value, noted.Groups["note"].Value));
                }
                else
                {
                    problems.Add(FormattableString.Invariant($"line {index + 1} is no page and no note of a new text: {line}"));
                }
            }

            return problems.Count == 0 ? notes : throw new NotesRefusedException(problems);
        }
    }
}
