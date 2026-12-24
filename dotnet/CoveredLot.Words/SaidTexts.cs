using System;
using System.Collections.Generic;
using System.Reflection;
using CoveredLot.Core;
using CoveredLot.Core.Languages;

namespace CoveredLot.Words
{
    /// <summary>A text as a language's table has it.</summary>
    /// <param name="Property">The property of the copy that says it, which has more than one text where it goes by a count, a colour or a place.</param>
    /// <param name="Key">Its key: the property's name, and the form where there are several.</param>
    /// <param name="English">Its English, with a line feed at each break made by hand.</param>
    public sealed record SaidText(string Property, string Key, string English);

    /// <summary>Every text a player can meet, which the copy tells when it is asked for each: a text is a property that says itself.</summary>
    public static class SaidTexts
    {
        /// <summary>The texts, each property's in the order it says them. The copy speaks English afterwards.</summary>
        public static IReadOnlyList<SaidText> All()
        {
            var heard = new Listener();
            Copy.Speak(heard);
            try
            {
                foreach (PropertyInfo property in typeof(Copy).GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    _ = property.GetValue(null);
                }
            }
            finally
            {
                Copy.Speak(EnglishWords.Instance);
            }

            return heard.Texts;
        }

        /// <summary>Speaks English, and keeps every text it is asked for.</summary>
        private sealed class Listener : IWords
        {
            private readonly Dictionary<string, SaidText> _byKey = new(StringComparer.Ordinal);
            private readonly List<SaidText> _texts = new();

            public Language Language => Language.English;

            public IReadOnlyList<SaidText> Texts => _texts;

            public string TextOf(string key, string english)
            {
                if (!_byKey.TryGetValue(key, out SaidText? known))
                {
                    known = new SaidText(key.Split('.')[0], key, english);
                    _byKey.Add(key, known);
                    _texts.Add(known);
                }

                return string.Equals(known.English, english, StringComparison.Ordinal)
                    ? english
                    : throw new InvalidOperationException("The key " + key + " has two texts: '" + known.English + "' and '" + english + "'.");
            }
        }
    }
}
