using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// What the phone's piece for Google's ads says to the game, as it writes it:
    /// <code>
    /// {"says": "consent", "answered": true, "form": false, "options": true, "may-load": true}
    /// {"says": "loaded", "ad": "rewarded"}
    /// {"says": "none", "ad": "between-levels"}
    /// {"says": "opened"}
    /// {"says": "earned"}
    /// {"says": "closed"}
    /// </code>
    /// Reading is strict: a text that holds anything else is a fault of one of the two.
    /// </summary>
    public static class GoogleAdsAnswerJson
    {
        private const string SaysMember = "says";
        private const string AnsweredMember = "answered";
        private const string FormMember = "form";
        private const string OptionsMember = "options";
        private const string MayLoadMember = "may-load";
        private const string AdMember = "ad";

        /// <summary>The kind's name, as the piece takes it and says it.</summary>
        public static string NameOf(AdKind kind) => kind == AdKind.Rewarded ? "rewarded" : "between-levels";

        /// <summary>The answer the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<GoogleAdsAnswer> Read(string text)
        {
            var problems = new List<FileProblem>();
            if (!(JsonReader.Parse(text) is JsonParseResult.Parsed parsed))
            {
                problems.Add(new FileProblem("$", "is not JSON"));
                return new FileLoadResult<GoogleAdsAnswer>.Invalid(problems);
            }

            GoogleAdsAnswer? answer = null;
            if (JsonFields.Of(parsed.Value, "$", problems) is JsonFields root)
            {
                answer = AnswerOf(root);
                root.RejectUnknownFields();
            }

            return answer != null && problems.Count == 0
                ? new FileLoadResult<GoogleAdsAnswer>.Loaded(answer)
                : new FileLoadResult<GoogleAdsAnswer>.Invalid(problems);
        }

        private static GoogleAdsAnswer? AnswerOf(JsonFields root)
        {
            string? says = root.RequiredString(SaysMember);
            switch (says)
            {
                case null:
                    return null;
                case "consent":
                    return ConsentOf(root);
                case "loaded":
                    return KindOf(root).TryGet(out AdKind loaded) ? new GoogleAdsAnswer.Loaded(loaded) : null;
                case "none":
                    return KindOf(root).TryGet(out AdKind missing) ? new GoogleAdsAnswer.NoneLoaded(missing) : null;
                case "opened":
                    return new GoogleAdsAnswer.Opened();
                case "earned":
                    return new GoogleAdsAnswer.Earned();
                case "closed":
                    return new GoogleAdsAnswer.Closed();
                default:
                    root.Report(SaysMember, "is nothing that Google's ads say");
                    return null;
            }
        }

        private static GoogleAdsAnswer.Consent? ConsentOf(JsonFields root)
        {
            bool? isAnswered = AnswerFields.BooleanIn(root, AnsweredMember);
            bool? formIsDue = AnswerFields.BooleanIn(root, FormMember);
            bool? hasOptions = AnswerFields.BooleanIn(root, OptionsMember);
            bool? mayLoad = AnswerFields.BooleanIn(root, MayLoadMember);
            return isAnswered != null && formIsDue != null && hasOptions != null && mayLoad != null
                ? new GoogleAdsAnswer.Consent(isAnswered.Value, formIsDue.Value, hasOptions.Value, mayLoad.Value)
                : null;
        }

        private static Option<AdKind> KindOf(JsonFields root) => AnswerFields.NamedIn(root, AdMember, Named, "is no kind of ad");

        private static Option<AdKind> Named(string name)
        {
            foreach (AdKind kind in new[] { AdKind.BetweenLevels, AdKind.Rewarded })
            {
                if (name == NameOf(kind))
                {
                    return Option.Some(kind);
                }
            }

            return Option.None<AdKind>();
        }
    }
}
