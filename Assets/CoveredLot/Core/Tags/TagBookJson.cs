using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Tags
{
    /// <summary>
    /// What the phone keeps of the kinds of tags the player knows (<see cref="TagBook"/>), in canonical JSON:
    /// <code>
    /// { "format": "covered-lot-tags", "formatVersion": 1, "explained": ["not", "sameAsAhead"] }
    /// </code>
    /// "explained" names each kind whose card the player has read, once, in the order of <see cref="TagKinds.All"/>. Reading is
    /// strict: a text that holds anything else is no book.
    /// </summary>
    public static class TagBookJson
    {
        public const string Format = "covered-lot-tags";
        public const int FormatVersion = 1;

        private const string ExplainedMember = "explained";

        public static string Write(TagBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(ExplainedMember, JsonOf(book)));

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<TagBook> Read(string text) => BookJson.Read<TagBook>(text, Format, FormatVersion, BookOf);

        /// <summary>The kinds alone, as the book lists them.</summary>
        internal static JsonArray JsonOf(TagBook book) => BookJson.ArrayOf(book.Explained, kind => new JsonString(NameOf(kind)));

        /// <summary>The book of the kinds that the member lists; null after reporting why it does not read.</summary>
        internal static TagBook? In(JsonFields root, string member)
        {
            if (!(root.RequiredArray(member) is JsonArray names))
            {
                return null;
            }

            Option<TagKind>[] kinds = names.Items.Select(KindNamed).ToArray();
            TagBook book = TagBook.Of(kinds.Where(kind => kind.HasValue).Select(kind => kind.Or(default)));
            bool isAsWritten = kinds.Length == book.Explained.Count && kinds.Select((kind, at) => kind == Option.Some(book.Explained[at])).All(isSame => isSame);
            if (!isAsWritten)
            {
                root.Report(member, "does not name kinds of tags, each once and in their order");
                return null;
            }

            return book;
        }

        private static TagBook? BookOf(JsonFields root, List<FileProblem> problems) => In(root, ExplainedMember);

        private static Option<TagKind> KindNamed(JsonValue item) =>
            item is JsonString name ? WireNames.Named(TagKinds.All, NameOf, name.Value) : Option.None<TagKind>();

        private static string NameOf(TagKind kind) => kind switch
        {
            TagKind.NotAColour => "not",
            TagKind.SameAsAhead => "sameAsAhead",
            TagKind.DiffersFromAhead => "differsFromAhead",
            TagKind.TouchesAColour => "touches",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The book has no name for this kind of tag."),
        };
    }
}
