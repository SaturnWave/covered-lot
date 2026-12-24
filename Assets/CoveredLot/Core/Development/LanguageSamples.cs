using CoveredLot.Core.Languages;
using PuzzleCore;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// A game that speaks every language, for the captures run and the screens' tests: German is the made-up longer one
    /// (<see cref="LongerWords"/>), and the others read English, but for how they count.
    /// </summary>
    public static class LanguageSamples
    {
        /// <summary>The words of every language.</summary>
        public static IWordTables Words { get; } = new EveryLanguage();

        /// <summary>The desk of a player who has chosen none yet, on an English phone.</summary>
        public static LanguageDesk Desk() => new(new Books(), Words, Option.Some(Language.English));

        private sealed class EveryLanguage : IWordTables
        {
            public bool Has(Language language) => language != Language.English;

            public IWords WordsOf(Language language) => language == LongerWords.Instance.Language ? LongerWords.Instance : new EnglishIn(language);
        }

        /// <summary>English words in a language that counts its own way.</summary>
        private sealed class EnglishIn : IWords
        {
            public EnglishIn(Language language) => Language = language;

            public Language Language { get; }

            public string TextOf(string key, string english) => english;
        }

        private sealed class Books : ILanguageBooks
        {
            private Option<LanguageBook> _book = Option.None<LanguageBook>();

            public Option<LanguageBook> Read() => _book;

            public void Write(LanguageBook book) => _book = Option.Some(book);
        }
    }
}
