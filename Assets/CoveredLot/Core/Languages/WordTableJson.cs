using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Languages
{
    /// <summary>
    /// A language's words (<see cref="WordTable"/>) as the file in the game's resources, in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-words", "formatVersion": 1, "language": "fr",
    ///   "texts": [ { "key": "BaysFree.other", "english": "{0} bays free", "text": "{0} emplacements libres" } ]
    /// }
    /// </code>
    /// A line broken by hand holds a line feed. Reading is strict: a text that holds anything else is no table, and neither is
    /// one with a key twice, or with a text whose places for what the game puts in, or whose lines, are not as many as those of
    /// its English: the screens have a place for each line.
    /// </summary>
    public static class WordTableJson
    {
        public const string Format = "covered-lot-words";
        public const int FormatVersion = 1;

        private const string LanguageMember = "language";
        private const string TextsMember = "texts";
        private const string KeyMember = "key";
        private const string EnglishMember = "english";
        private const string TextMember = "text";

        /// <summary>The place of a counted text's count, which the form for one may have or leave out: "1 bay free".</summary>
        private const int CountPlace = 0;

        public static string Write(WordTable table)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(LanguageMember, new JsonString(LanguageRules.TagOf(table.Language))));
            members.Add(new JsonMember(TextsMember, BookJson.ArrayOf(table.Texts, text => new JsonObject(new[]
            {
                new JsonMember(KeyMember, new JsonString(text.Key)),
                new JsonMember(EnglishMember, new JsonString(text.English)),
                new JsonMember(TextMember, new JsonString(text.Text)),
            }))));
            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The table the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<WordTable> Read(string text) => BookJson.Read<WordTable>(text, Format, FormatVersion, TableOf);

        private static WordTable? TableOf(JsonFields root, List<FileProblem> problems)
        {
            string? tag = root.RequiredString(LanguageMember);
            JsonArray? values = root.RequiredArray(TextsMember);
            if (tag == null || values == null)
            {
                return null;
            }

            if (!LanguageRules.Of(tag).TryGet(out Language language))
            {
                root.Report(LanguageMember, "is no language of the game");
                return null;
            }

            var texts = new List<TranslatedText>(values.Items.Count);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < values.Items.Count; index++)
            {
                string path = JsonPath.Index(root.PathOf(TextsMember), index);
                if (JsonFields.Of(values.Items[index], path, problems) is JsonFields fields && TextIn(fields, keys) is TranslatedText text)
                {
                    texts.Add(text);
                }
            }

            return problems.Count == 0 ? new WordTable(language, ReadOnlyArray.CopyOf(texts)) : null;
        }

        /// <summary>A text of the table; null after reporting why it does not read.</summary>
        private static TranslatedText? TextIn(JsonFields fields, HashSet<string> keys)
        {
            string? key = fields.RequiredString(KeyMember);
            string? english = fields.RequiredString(EnglishMember);
            string? text = fields.RequiredString(TextMember);
            fields.RejectUnknownFields();
            if (key == null || english == null || text == null)
            {
                return null;
            }

            if (!keys.Add(key))
            {
                fields.Report(KeyMember, "is there twice");
                return null;
            }

            if (!HasThePlacesOf(key, english, text))
            {
                fields.Report(TextMember, "has other places than its English");
                return null;
            }

            if (LinesIn(text) != LinesIn(english))
            {
                fields.Report(TextMember, "has another number of lines than its English");
                return null;
            }

            return new TranslatedText(key, english, text);
        }

        /// <summary>Whether what the game puts into the text has the places it has in the English, and no others.</summary>
        private static bool HasThePlacesOf(string key, string english, string text)
        {
            bool mayLackTheCount = key.EndsWith(CountedText.OneSuffix, StringComparison.Ordinal);
            return PlacesThatCount(english, mayLackTheCount).SequenceEqual(PlacesThatCount(text, mayLackTheCount));
        }

        private static int LinesIn(string text) => text.Count(character => character == '\n') + 1;

        private static IEnumerable<int> PlacesThatCount(string pattern, bool mayLackTheCount) =>
            Pattern.PlacesIn(pattern).Where(place => !(mayLackTheCount && place == CountPlace));
    }
}
