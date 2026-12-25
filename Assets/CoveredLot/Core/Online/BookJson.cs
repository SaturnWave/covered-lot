using System;
using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// What the books the phone keeps beside the save share, the Daily Lot's, the league's, the duels' and the others, and a
    /// pack's index with them: each is an object in canonical JSON that names its format and its version, and is read strictly.
    /// This file needs nothing but the engine, as dotnet/CoveredLot.PackParts compiles it too; what some of the books hold
    /// alike is in BookJsonValues.cs.
    /// </summary>
    internal static partial class BookJson
    {
        private const string FormatMember = "format";
        private const string FormatVersionMember = "formatVersion";

        /// <summary>The members a book of the format begins with.</summary>
        internal static List<JsonMember> Begin(string format, int version) => new()
        {
            new(FormatMember, new JsonString(format)),
            new(FormatVersionMember, new JsonInteger(version)),
        };

        /// <summary>Adds a mark that is there, as true, or not at all.</summary>
        internal static void AddMark(List<JsonMember> members, string member, bool isSo)
        {
            if (isSo)
            {
                members.Add(new JsonMember(member, JsonBoolean.True));
            }
        }

        internal static JsonArray ArrayOf<T>(ReadOnlyArray<T> items, Func<T, JsonValue> jsonOf)
        {
            var values = new List<JsonValue>(items.Count);
            foreach (T item in items)
            {
                values.Add(jsonOf(item));
            }

            return new JsonArray(values);
        }

        /// <summary>
        /// The book of the format that the text holds, or every problem found, each with its path. What follows the format and
        /// the version, <paramref name="bookOf"/> reads: null after reporting why not.
        /// </summary>
        internal static FileLoadResult<T> Read<T>(string text, string format, int version, Func<JsonFields, List<FileProblem>, T?> bookOf)
            where T : class
        {
            var problems = new List<FileProblem>();
            if (!(JsonReader.Parse(text) is JsonParseResult.Parsed parsed))
            {
                problems.Add(new FileProblem("$", "is not JSON"));
                return new FileLoadResult<T>.Invalid(problems);
            }

            if (!(JsonFields.Of(parsed.Value, "$", problems) is JsonFields root))
            {
                return new FileLoadResult<T>.Invalid(problems);
            }

            string? named = root.RequiredString(FormatMember);
            if (named != null && named != format)
            {
                root.Report(FormatMember, "is not " + format);
            }

            _ = root.RequiredInteger(FormatVersionMember, version, version);
            T? book = bookOf(root, problems);
            root.RejectUnknownFields();
            return book != null && problems.Count == 0
                ? new FileLoadResult<T>.Loaded(book)
                : new FileLoadResult<T>.Invalid(problems);
        }
    }
}
