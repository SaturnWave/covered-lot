using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CoveredLot.Core.Languages;
using Xunit;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The collection of the tests that change the words the copy speaks, or list them: every other test reads the copy too, so
    /// none runs beside these.
    /// </summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class SpokenWords
    {
        public const string Name = "the words the copy speaks";

        /// <summary>Every text a player can meet, by the key a language's table has it by, with its English, in the keys' order: each property of the copy says its own.</summary>
        internal static IReadOnlyDictionary<string, string> Entries()
        {
            var asked = new RecordingWords();
            Speaking(asked, () =>
            {
                foreach (PropertyInfo property in typeof(Copy).GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    _ = property.GetValue(null);
                }
            });
            return asked.Texts;
        }

        /// <summary>A table of the language with these texts, each with the key and the English the game has for it.</summary>
        internal static WordTable TableOf(Language language, params (string Key, string Text)[] texts)
        {
            IReadOnlyDictionary<string, string> entries = Entries();
            return new WordTable(language, PuzzleCore.ReadOnlyArray.CopyOf(texts.Select(text => new TranslatedText(text.Key, entries[text.Key], text.Text))));
        }

        /// <summary>Does this while the copy speaks these words, and has it speak English again.</summary>
        internal static void Speaking(IWords words, Action act)
        {
            Copy.Speak(words);
            try
            {
                act();
            }
            finally
            {
                Copy.Speak(EnglishWords.Instance);
            }
        }

        /// <summary>Speaks English and keeps every text asked for.</summary>
        private sealed class RecordingWords : IWords
        {
            private readonly SortedDictionary<string, string> _texts = new(StringComparer.Ordinal);

            public Language Language => Language.English;

            public IReadOnlyDictionary<string, string> Texts => _texts;

            public string TextOf(string key, string english)
            {
                if (_texts.TryGetValue(key, out string? known) && !string.Equals(known, english, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("The key " + key + " has two texts: '" + known + "' and '" + english + "'.");
                }

                _texts[key] = english;
                return english;
            }
        }
    }
}
