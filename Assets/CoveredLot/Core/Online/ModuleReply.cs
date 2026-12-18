using System;
using System.Collections.Generic;
using System.Globalization;
using PuzzleCore.Json;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// Reads a module function's answer from Cloud Code's reply (Q171): an object whose "output" is the answer the function
    /// returned. The reply's other members are Cloud Code's and are left alone.
    /// </summary>
    internal static class ModuleReply
    {
        /// <summary>The member of Cloud Code's reply that holds a function's answer.</summary>
        public const string OutputMember = "output";

        /// <summary>
        /// The answer that <paramref name="answerOf"/> reads from the reply's output, or every problem found, each with its
        /// path. The reader reports each problem it finds, and gives null when it found one.
        /// </summary>
        public static FileLoadResult<T> Read<T>(string reply, Func<JsonFields, T?> answerOf)
            where T : class =>
            Read<T>(reply, (answer, problems) => answerOf(answer));

        /// <summary>
        /// As the reader above, for a reader that also reads values the output's fields do not lead to, such as an array's
        /// objects: it gets the list of problems too, to read them with.
        /// </summary>
        public static FileLoadResult<T> Read<T>(string reply, Func<JsonFields, List<FileProblem>, T?> answerOf)
            where T : class
        {
            var problems = new List<FileProblem>();
            JsonParseResult parse = JsonReader.Parse(reply);
            if (!(parse is JsonParseResult.Parsed parsed))
            {
                string where = parse is JsonParseResult.Failed failed
                    ? "line " + failed.Position.Line.ToString(CultureInfo.InvariantCulture) + ", column " + failed.Position.Column.ToString(CultureInfo.InvariantCulture) + ": " + failed.Message
                    : "the reply is not JSON";
                problems.Add(new FileProblem("$", where));
                return new FileLoadResult<T>.Invalid(problems);
            }

            JsonFields? answer = JsonFields.Of(parsed.Value, "$", problems)?.RequiredObject(OutputMember);
            T? read = answer == null ? null : answerOf(answer, problems);
            return read != null && problems.Count == 0
                ? new FileLoadResult<T>.Loaded(read)
                : new FileLoadResult<T>.Invalid(problems);
        }
    }
}
