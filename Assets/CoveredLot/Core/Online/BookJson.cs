using System;
using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// What the books the phone keeps beside the save share, the Daily Lot's, the league's, the duels' and the others: each is
    /// an object in canonical JSON that names its format and its version first, and is read strictly.
    /// </summary>
    internal static class BookJson
    {
        private const string FormatMember = "format";
        private const string FormatVersionMember = "formatVersion";

        /// <summary>The members a book of the format begins with.</summary>
        internal static List<JsonMember> Begin(string format, int version) => new()
        {
            new(FormatMember, new JsonString(format)),
            new(FormatVersionMember, new JsonInteger(version)),
        };

        internal static JsonArray ArrayOf<T>(ReadOnlyArray<T> items, Func<T, JsonValue> jsonOf)
        {
            var values = new List<JsonValue>(items.Count);
            foreach (T item in items)
            {
                values.Add(jsonOf(item));
            }

            return new JsonArray(values);
        }

        /// <summary>A player's generated name as the server's answers write it: its two numbers.</summary>
        internal static JsonArray NameOf(LeagueName name) => new(new JsonValue[] { new JsonInteger(name.First), new JsonInteger(name.Second) });

        /// <summary>
        /// Whether the optional member reads: absent, as None, or a moment in seconds since 1970-01-01 UTC; false after reporting
        /// why not.
        /// </summary>
        internal static bool OptionalMomentIn(JsonFields fields, string member, out Option<UtcInstant> moment)
        {
            moment = Option.None<UtcInstant>();
            if (fields.Optional(member) == null)
            {
                return true;
            }

            if (!(fields.RequiredInteger(member, 0, long.MaxValue) is long seconds))
            {
                return false;
            }

            moment = Option.Some(new UtcInstant(seconds));
            return true;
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
