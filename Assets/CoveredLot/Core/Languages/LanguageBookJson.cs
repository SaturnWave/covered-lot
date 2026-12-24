using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore.Json;

namespace CoveredLot.Core.Languages
{
    /// <summary>
    /// What the phone keeps of the language the player chose (<see cref="LanguageBook"/>), in canonical JSON:
    /// <code>
    /// { "format": "covered-lot-language", "formatVersion": 1, "language": "pt-BR" }
    /// </code>
    /// "language" is the language's tag (<see cref="LanguageRules.TagOf"/>). Reading is strict: a text that holds anything else
    /// is no book.
    /// </summary>
    public static class LanguageBookJson
    {
        public const string Format = "covered-lot-language";
        public const int FormatVersion = 1;

        private const string LanguageMember = "language";

        public static string Write(LanguageBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(LanguageMember, new JsonString(LanguageRules.TagOf(book.Chosen))));

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<LanguageBook> Read(string text) => BookJson.Read<LanguageBook>(text, Format, FormatVersion, (root, _) => BookOf(root));

        private static LanguageBook? BookOf(JsonFields root)
        {
            if (!(root.RequiredString(LanguageMember) is string tag))
            {
                return null;
            }

            if (LanguageRules.Of(tag).TryGet(out Language language))
            {
                return new LanguageBook(language);
            }

            root.Report(LanguageMember, "is no language of the game");
            return null;
        }
    }
}
