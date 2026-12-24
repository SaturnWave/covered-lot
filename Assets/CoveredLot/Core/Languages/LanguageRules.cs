using System;
using PuzzleCore;

namespace CoveredLot.Core.Languages
{
    /// <summary>
    /// What the game has to know of each language besides its words: the tag it goes by, its own name, how it counts, and what
    /// it sets between the thousands of a number and between two words. The words themselves are in a table of their own
    /// (<see cref="WordTable"/>).
    /// </summary>
    public static class LanguageRules
    {
        /// <summary>Between the thousands of a French number: a space at which no line breaks.</summary>
        private const string FixedSpace = "\u00A0";

        /// <summary>Every language, in the order the settings list them.</summary>
        public static ReadOnlyArray<Language> All { get; } = ReadOnlyArray.Of(
            Language.English,
            Language.French,
            Language.German,
            Language.Italian,
            Language.Spanish,
            Language.BrazilianPortuguese,
            Language.Japanese,
            Language.Korean);

        /// <summary>The tag the language goes by in the save and in the name of its table's file: "fr", "pt-BR".</summary>
        public static string TagOf(Language language) => language switch
        {
            Language.English => "en",
            Language.French => "fr",
            Language.German => "de",
            Language.Italian => "it",
            Language.Spanish => "es",
            Language.BrazilianPortuguese => "pt-BR",
            Language.Japanese => "ja",
            Language.Korean => "ko",
            _ => throw Unknown(language),
        };

        /// <summary>The language of the tag; none where no language of the game goes by it.</summary>
        public static Option<Language> Of(string tag)
        {
            foreach (Language language in All)
            {
                if (string.Equals(TagOf(language), tag, StringComparison.Ordinal))
                {
                    return Option.Some(language);
                }
            }

            return Option.None<Language>();
        }

        /// <summary>
        /// The game's language for a phone set to this tag: the one whose first part is the tag's, so "fr-CA" reads French and
        /// "pt-PT" Brazilian Portuguese, the nearest the game has; none for a language the game does not speak.
        /// </summary>
        public static Option<Language> ForAPhoneSetTo(string tag)
        {
            foreach (Language language in All)
            {
                if (string.Equals(FirstPartOf(TagOf(language)), FirstPartOf(tag), StringComparison.OrdinalIgnoreCase))
                {
                    return Option.Some(language);
                }
            }

            return Option.None<Language>();
        }

        /// <summary>The language's name in the language itself, by which its speakers find it whatever the game speaks now.</summary>
        public static string OwnNameOf(Language language) => language switch
        {
            Language.English => "English",
            Language.French => "Fran\u00E7ais",
            Language.German => "Deutsch",
            Language.Italian => "Italiano",
            Language.Spanish => "Espa\u00F1ol",
            Language.BrazilianPortuguese => "Portugu\u00EAs (Brasil)",
            Language.Japanese => "\u65E5\u672C\u8A9E",
            Language.Korean => "\uD55C\uAD6D\uC5B4",
            _ => throw Unknown(language),
        };

        /// <summary>
        /// The form of a counted text for this count: English, German, Italian and Spanish have one for 1 alone, French and
        /// Brazilian Portuguese for 0 and 1, and Japanese and Korean the same for every count.
        /// </summary>
        internal static CountForm FormFor(Language language, int count) => language switch
        {
            Language.English or Language.German or Language.Italian or Language.Spanish => count == 1 ? CountForm.One : CountForm.Other,
            Language.French or Language.BrazilianPortuguese => count is 0 or 1 ? CountForm.One : CountForm.Other,
            Language.Japanese or Language.Korean => CountForm.Other,
            _ => throw Unknown(language),
        };

        /// <summary>How the language ends the number of this place: English goes by the last digits, French ends the first alone in a way of its own, and the others end all alike.</summary>
        internal static PlaceForm PlaceFormFor(Language language, int place) => language switch
        {
            Language.English => EnglishPlaceFormFor(place),
            Language.French => place == 1 ? PlaceForm.First : PlaceForm.Other,
            Language.German or Language.Italian or Language.Spanish or Language.BrazilianPortuguese or Language.Japanese or Language.Korean => PlaceForm.Other,
            _ => throw Unknown(language),
        };

        /// <summary>What stands between the thousands of a number: "1,586" in English, "1.586" in German.</summary>
        internal static string BetweenThousands(Language language) => language switch
        {
            Language.English or Language.Japanese or Language.Korean => ",",
            Language.German or Language.Italian or Language.Spanish or Language.BrazilianPortuguese => ".",
            Language.French => FixedSpace,
            _ => throw Unknown(language),
        };

        /// <summary>What stands between two words, where lines that a design breaks by hand are put on one: a space, and nothing in Japanese.</summary>
        internal static string BetweenWords(Language language) => language == Language.Japanese ? string.Empty : " ";

        private static PlaceForm EnglishPlaceFormFor(int place) => (place % 100) is >= 11 and <= 13
            ? PlaceForm.Other
            : (place % 10) switch
            {
                1 => PlaceForm.First,
                2 => PlaceForm.Second,
                3 => PlaceForm.Third,
                _ => PlaceForm.Other,
            };

        private static string FirstPartOf(string tag)
        {
            int end = tag.IndexOf('-', StringComparison.Ordinal);
            return end < 0 ? tag : tag.Substring(0, end);
        }

        private static ArgumentOutOfRangeException Unknown(Language language) =>
            new(nameof(language), language, "The game has no rules for this language.");
    }
}
