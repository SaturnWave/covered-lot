using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Languages;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The phone's book of the player's language in memory, with every book written, in order.</summary>
    internal sealed class MemoryLanguageBooks : ILanguageBooks
    {
        private Option<LanguageBook> _kept;

        public List<LanguageBook> Written { get; } = new();

        /// <summary>The books of a player who chose this language before.</summary>
        public static MemoryLanguageBooks With(Language chosen) => new() { _kept = Option.Some(new LanguageBook(chosen)) };

        public Option<LanguageBook> Read() => _kept;

        public void Write(LanguageBook book)
        {
            Written.Add(book);
            _kept = Option.Some(book);
        }
    }

    /// <summary>A build that holds these languages' words.</summary>
    internal sealed class HeldWords : IWordTables
    {
        private readonly WordTable[] _tables;

        public HeldWords(params WordTable[] tables) => _tables = tables;

        /// <summary>The same with tables that translate nothing yet.</summary>
        public static HeldWords Of(params Language[] languages) =>
            new(languages.Select(language => new WordTable(language, ReadOnlyArray.Empty<TranslatedText>())).ToArray());

        public bool Has(Language language) => _tables.Any(table => table.Language == language);

        public IWords WordsOf(Language language) => _tables.Single(table => table.Language == language);
    }
}
