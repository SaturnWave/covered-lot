using System;
using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Languages
{
    /// <summary>
    /// Which language the game speaks (Q117): the one the player chose, or, until they choose, the one their phone is set to. It
    /// speaks English where it has no words of that language.
    /// </summary>
    public sealed class LanguageDesk
    {
        private readonly ILanguageBooks _books;
        private readonly IWordTables _tables;

        /// <param name="books">Where the player's choice is kept.</param>
        /// <param name="tables">The words the game has besides the English ones.</param>
        /// <param name="phone">The game's language for the phone as it is set; None where the game has none for it.</param>
        public LanguageDesk(ILanguageBooks books, IWordTables tables, Option<Language> phone)
        {
            _books = books;
            _tables = tables;
            Offered = ReadOnlyArray.CopyOf(LanguageRules.All.Where(language => language == Language.English || tables.Has(language)));
            Option<Language> wanted = books.Read().TryGet(out LanguageBook? kept) ? Option.Some(kept.Chosen) : phone;
            Words = WordsOf(wanted.TryGet(out Language language) && Offers(language) ? language : Language.English);
        }

        /// <summary>The languages the game can speak, in the settings' order: English, and each whose words it has.</summary>
        public ReadOnlyArray<Language> Offered { get; }

        /// <summary>The words the game speaks.</summary>
        public IWords Words { get; private set; }

        /// <summary>The player has chosen this language, one of those <see cref="Offered"/>.</summary>
        public void Choose(Language language)
        {
            if (!Offers(language))
            {
                throw new ArgumentOutOfRangeException(nameof(language), language, "The game has no words of this language.");
            }

            _books.Write(new LanguageBook(language));
            Words = WordsOf(language);
        }

        private bool Offers(Language language) => Offered.Contains(language);

        private IWords WordsOf(Language language) => language == Language.English ? EnglishWords.Instance : _tables.WordsOf(language);
    }
}
