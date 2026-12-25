using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore.Json;
using SharedClient;

namespace CoveredLot.Core.Surveys
{
    /// <summary>
    /// What the phone keeps of the question whose fault a fail was (<see cref="SurveyBook"/>), in canonical JSON:
    /// <code>
    /// { "format": "covered-lot-survey", "formatVersion": 1, "lastAsked": 1798027200 }
    /// </code>
    /// The moment is in seconds since 1970-01-01 UTC. Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class SurveyBookJson
    {
        public const string Format = "covered-lot-survey";
        public const int FormatVersion = 1;

        private const string LastAskedMember = "lastAsked";

        public static string Write(SurveyBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(LastAskedMember, new JsonInteger(book.LastAsked.UnixSeconds)));

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<SurveyBook> Read(string text) => BookJson.Read<SurveyBook>(text, Format, FormatVersion, BookOf);

        private static SurveyBook? BookOf(JsonFields root, List<FileProblem> problems) =>
            root.RequiredInteger(LastAskedMember, 0, long.MaxValue) is long seconds ? new SurveyBook(new UtcInstant(seconds)) : null;
    }
}
