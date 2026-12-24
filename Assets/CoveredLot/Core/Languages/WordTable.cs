using System;
using System.Collections.Generic;
using PuzzleCore;

namespace CoveredLot.Core.Languages
{
    /// <summary>
    /// The game's words in another language. A text the table lacks reads English, and so does one whose English has changed
    /// since it was translated: the translation says what the game said then.
    /// </summary>
    public sealed class WordTable : IWords
    {
        private readonly Dictionary<string, TranslatedText> _byKey;

        /// <param name="language">The language of the words.</param>
        /// <param name="texts">The texts, each key once.</param>
        public WordTable(Language language, ReadOnlyArray<TranslatedText> texts)
        {
            Language = language;
            Texts = texts;
            _byKey = new Dictionary<string, TranslatedText>(texts.Count, StringComparer.Ordinal);
            foreach (TranslatedText text in texts)
            {
                _byKey.Add(text.Key, text);
            }
        }

        public Language Language { get; }

        /// <summary>The texts, in the order of the table's file.</summary>
        public ReadOnlyArray<TranslatedText> Texts { get; }

        public string TextOf(string key, string english) =>
            _byKey.TryGetValue(key, out TranslatedText? text) && string.Equals(text.English, english, StringComparison.Ordinal) ? text.Text : english;
    }
}
