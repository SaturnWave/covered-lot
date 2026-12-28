using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// What the phone's piece for Google Play Games says to the game, as it writes it:
    /// <code>
    /// {"says": "code", "code": "4/0Ab…"}
    /// {"says": "none"}
    /// </code>
    /// Reading is strict: a text that holds anything else is a fault of one of the two. A code that has not the form of one is
    /// Google's, not theirs, and is no use to the game, so with it the player counts as not signed in.
    /// </summary>
    public static class PlayGamesAnswerJson
    {
        private const string SaysMember = "says";
        private const string CodeMember = "code";

        /// <summary>The answer the text holds, or every problem found, each with its path, and none with the text.</summary>
        public static FileLoadResult<PlayGamesAnswer> Read(string text)
        {
            var problems = new List<FileProblem>();
            if (!(JsonReader.Parse(text) is JsonParseResult.Parsed parsed))
            {
                problems.Add(new FileProblem("$", "is not JSON"));
                return new FileLoadResult<PlayGamesAnswer>.Invalid(problems);
            }

            PlayGamesAnswer? answer = null;
            if (JsonFields.Of(parsed.Value, "$", problems) is JsonFields root)
            {
                answer = AnswerOf(root);
                root.RejectUnknownFields();
            }

            return answer != null && problems.Count == 0
                ? new FileLoadResult<PlayGamesAnswer>.Loaded(answer)
                : new FileLoadResult<PlayGamesAnswer>.Invalid(problems);
        }

        private static PlayGamesAnswer? AnswerOf(JsonFields root)
        {
            switch (root.RequiredString(SaysMember))
            {
                case null:
                    return null;
                case "code":
                    return root.RequiredString(CodeMember) is string code ? new PlayGamesAnswer(PlayGamesCode.Parse(code)) : null;
                case "none":
                    return new PlayGamesAnswer(Option.None<PlayGamesCode>());
                default:
                    root.Report(SaysMember, "is nothing that Google Play Games says");
                    return null;
            }
        }
    }
}
