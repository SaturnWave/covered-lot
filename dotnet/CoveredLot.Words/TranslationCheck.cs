using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Languages;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Words
{
    /// <summary>
    /// Holds a translation to the game's texts before it becomes the table the game speaks: each text the language needs is
    /// there once, made from the English the game says today, with its places and its lines, and with none of the words the
    /// game keeps out (<see cref="WordsKeptOut"/>).
    /// </summary>
    public static class TranslationCheck
    {
        /// <exception cref="TranslationRefusedException">The translation is not whole, or a text of it is not sound.</exception>
        public static WordTable TableOf(Translation translation, IReadOnlyList<SaidText> said)
        {
            List<TranslatedText> written = translation.Texts.Where(text => text.Text.Length > 0).ToList();
            Dictionary<string, SaidText> needed = said.Where(text => NeededTexts.Needs(translation.Language, text.Key)).ToDictionary(text => text.Key, StringComparer.Ordinal);
            var there = new HashSet<string>(written.Select(text => text.Key), StringComparer.Ordinal);
            List<string> problems = needed.Keys.Where(key => !there.Contains(key)).Select(key => key + " has no text")
                .Concat(written.GroupBy(text => text.Key, StringComparer.Ordinal).Where(rows => rows.Skip(1).Any()).Select(rows => rows.Key + " is there twice"))
                .Concat(written.SelectMany(text => ProblemsOf(text, needed, translation.Language)))
                .ToList();
            return problems.Count == 0 ? new WordTable(translation.Language, ReadOnlyArray.CopyOf(written)) : throw new TranslationRefusedException(problems);
        }

        /// <summary>What does not stop a table, but wants a look on the screens: each line that is longer than its room, and each character the fonts may lack.</summary>
        public static IEnumerable<string> WorthALook(WordTable table)
        {
            foreach (TranslatedText text in table.Texts)
            {
                int room = LineRoom.For(table.Language, new SaidText(text.Key, text.Key, text.English));
                foreach (string line in text.Text.Split('\n').Where(line => line.Length > room))
                {
                    yield return FormattableString.Invariant($"{text.Key} has a line of {line.Length} characters, where {room} fit: {line}");
                }
            }

            string beyond = string.Concat(table.Texts.SelectMany(text => text.Text).Where(IsBeyondTheFirstFonts).Distinct().Order());
            if (beyond.Length > 0)
            {
                yield return "characters beyond ASCII and Latin-1, which the fonts must have: " + beyond;
            }
        }

        private static IEnumerable<string> ProblemsOf(TranslatedText text, Dictionary<string, SaidText> needed, Language language)
        {
            if (!needed.TryGetValue(text.Key, out SaidText? said))
            {
                return new[] { text.Key + " is no text this language needs" };
            }

            if (!string.Equals(said.English, text.English, StringComparison.Ordinal))
            {
                return new[] { text.Key + " was made from other English: '" + text.English + "', where the game says '" + said.English + "'" };
            }

            return FaultsOf(text, language).Select(fault => text.Key + " " + fault)
                .Concat(WordsKeptOut.In(language, text.Text).Select(word => text.Key + " has the word '" + word + "', which the game keeps out"));
        }

        /// <summary>The faults the game itself would refuse the text for: other places than its English, or another number of lines.</summary>
        private static IEnumerable<string> FaultsOf(TranslatedText text, Language language) =>
            WordTableJson.Read(WordTableJson.Write(new WordTable(language, ReadOnlyArray.Of(text)))) is FileLoadResult<WordTable>.Invalid invalid
                ? invalid.Problems.Select(problem => problem.Message)
                : Enumerable.Empty<string>();

        private static bool IsBeyondTheFirstFonts(char character) => character > '\u00FF';
    }
}
