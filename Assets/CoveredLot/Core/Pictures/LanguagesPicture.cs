using System.Linq;
using CoveredLot.Core.Languages;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The page of the languages (Q234; docs/design-q198/pick/settings.html, "language"): each the game speaks by the name its
    /// own speakers give it, so that a player finds theirs whatever the game speaks now.
    /// </summary>
    public sealed class LanguagesPicture
    {
        private const string Portuguese = "PORTUGU\u00CAS";

        private LanguagesPicture(ReadOnlyArray<LanguageRow> rows, string spoken)
        {
            Rows = rows;
            Spoken = spoken;
        }

        /// <summary>"LANGUAGE", over the page and over the settings' plate that opens it.</summary>
        public string Heading { get; } = Copy.LanguageHead;

        /// <summary>
        /// The language the game speaks, as that plate reads: "ENGLISH". On an inner screen the plate is half as wide, so the one
        /// Portuguese there is goes without its country.
        /// </summary>
        public string Spoken { get; }

        public ReadOnlyArray<LanguageRow> Rows { get; }

        public static LanguagesPicture Of(ReadOnlyArray<Language> offered, Language spoken) => new(
            ReadOnlyArray.CopyOf(offered.Select(language => new LanguageRow(language, LanguageRules.OwnNameOf(language), language == spoken))),
            spoken == Language.BrazilianPortuguese ? Portuguese : Copy.Caps(LanguageRules.OwnNameOf(spoken)));
    }

    /// <summary>One language of the page, a choice like any other of the settings: the one the game speaks is marked.</summary>
    public sealed class LanguageRow
    {
        internal LanguageRow(Language language, string name, bool isSpoken)
        {
            Language = language;
            Name = name;
            IsSpoken = isSpoken;
        }

        public Language Language { get; }

        /// <summary>The language's own name: "Deutsch".</summary>
        public string Name { get; }

        public bool IsSpoken { get; }
    }
}
