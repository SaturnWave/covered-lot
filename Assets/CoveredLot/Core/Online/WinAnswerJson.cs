using System;
using System.Collections.Generic;
using System.Globalization;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Records;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// SubmitWin's answer on the wire (Q171), spelt here once for both ends: the module writes its answer with these names,
    /// and the phone reads Cloud Code's reply with <see cref="Read"/>. Cloud Code puts a function's answer in the "output"
    /// of its reply. The answer is <c>{"verdict":"accepted","level":"greybox-jam-1-a-0000","stars":3,"levelBest":3,
    /// "totalStars":3}</c> or <c>{"verdict":"refused","refusal":"not-won"}</c>.
    /// </summary>
    public static class WinAnswerJson
    {
        /// <summary>The member of Cloud Code's reply that holds a function's answer.</summary>
        public const string OutputMember = "output";

        public const string VerdictMember = "verdict";

        /// <summary>A refused answer's other member: the name of the first check the record failed.</summary>
        public const string RefusalMember = "refusal";

        public const string LevelMember = "level";

        public const string StarsMember = "stars";

        public const string LevelBestMember = "levelBest";

        public const string TotalStarsMember = "totalStars";

        public const string AcceptedVerdict = "accepted";

        public const string RefusedVerdict = "refused";

        private const long FewestStars = (long)StarRating.One;
        private const long MostStars = (long)StarRating.Three;

        /// <summary>Every refusal, in the order of the module's checks, through which a name is read back.</summary>
        private static readonly ReadOnlyArray<Refusal> Refusals = ReadOnlyArray.CopyOf(new[]
        {
            Refusal.Malformed, Refusal.UnsupportedVersion, Refusal.UnknownLevel, Refusal.NotCampaign, Refusal.InvalidReplay, Refusal.NotWon,
        });

        /// <summary>The refusal as the answer spells it.</summary>
        public static string NameOf(Refusal reason) => reason switch
        {
            Refusal.Malformed => "malformed",
            Refusal.UnsupportedVersion => "unsupported-version",
            Refusal.UnknownLevel => "unknown-level",
            Refusal.NotCampaign => "not-campaign",
            Refusal.InvalidReplay => "invalid-replay",
            Refusal.NotWon => "not-won",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a refusal."),
        };

        /// <summary>The refusal the answer spells so; None for any other text.</summary>
        public static Option<Refusal> RefusalNamed(string name)
        {
            foreach (Refusal reason in Refusals)
            {
                if (string.Equals(NameOf(reason), name, StringComparison.Ordinal))
                {
                    return Option.Some(reason);
                }
            }

            return Option.None<Refusal>();
        }

        /// <summary>
        /// The answer in Cloud Code's reply to SubmitWin, or every problem found, each with its path. The reply is an object
        /// whose "output" is the answer; its other members are Cloud Code's and are left alone. The answer, the module's own,
        /// is read strictly: a verdict, accepted or refused, and only that verdict's members. An accepted answer holds a
        /// level id, the attempt's stars and the level's best stars, each 1 to 3 and the best no lower than the attempt's,
        /// and a total of best stars no lower than the level's best; a refused one holds the name of a refusal.
        /// </summary>
        public static FileLoadResult<WinAnswer> Read(string reply)
        {
            var problems = new List<FileProblem>();
            JsonParseResult parse = JsonReader.Parse(reply);
            if (!(parse is JsonParseResult.Parsed parsed))
            {
                string where = parse is JsonParseResult.Failed failed
                    ? "line " + failed.Position.Line.ToString(CultureInfo.InvariantCulture) + ", column " + failed.Position.Column.ToString(CultureInfo.InvariantCulture) + ": " + failed.Message
                    : "the reply is not JSON";
                problems.Add(new FileProblem("$", where));
                return new FileLoadResult<WinAnswer>.Invalid(problems);
            }

            JsonFields? answer = JsonFields.Of(parsed.Value, "$", problems)?.RequiredObject(OutputMember);
            WinAnswer? read = answer == null ? null : AnswerOf(answer);
            return read != null && problems.Count == 0
                ? new FileLoadResult<WinAnswer>.Loaded(read)
                : new FileLoadResult<WinAnswer>.Invalid(problems);
        }

        /// <summary>The answer the fields hold; null after reporting each problem.</summary>
        private static WinAnswer? AnswerOf(JsonFields answer)
        {
            WinAnswer? read;
            switch (answer.RequiredString(VerdictMember))
            {
                case AcceptedVerdict:
                    read = AcceptedOf(answer);
                    break;
                case RefusedVerdict:
                    read = RefusedOf(answer);
                    break;
                case null:
                    return null;
                default:
                    answer.Report(VerdictMember, "is neither " + AcceptedVerdict + " nor " + RefusedVerdict);
                    return null;
            }

            answer.RejectUnknownFields();
            return read;
        }

        private static WinAnswer? AcceptedOf(JsonFields answer)
        {
            string? levelText = answer.RequiredString(LevelMember);
            long? stars = answer.RequiredInteger(StarsMember, FewestStars, MostStars);
            long? levelBest = answer.RequiredInteger(LevelBestMember, FewestStars, MostStars);
            long? totalStars = answer.RequiredInteger(TotalStarsMember, FewestStars, int.MaxValue);
            if (levelText == null || stars == null || levelBest == null || totalStars == null)
            {
                return null;
            }

            if (!LevelId.Parse(levelText).TryGet(out LevelId level))
            {
                answer.Report(LevelMember, "is not a level id");
                return null;
            }

            if (levelBest.Value < stars.Value)
            {
                answer.Report(LevelBestMember, "is below the attempt's stars");
                return null;
            }

            if (totalStars.Value < levelBest.Value)
            {
                answer.Report(TotalStarsMember, "is below the level's best stars");
                return null;
            }

            return new WinAnswer.Accepted(
                level,
                stars: (StarRating)stars.Value,
                levelBest: (StarRating)levelBest.Value,
                totalStars: (int)totalStars.Value);
        }

        private static WinAnswer? RefusedOf(JsonFields answer)
        {
            string? name = answer.RequiredString(RefusalMember);
            if (name == null)
            {
                return null;
            }

            if (RefusalNamed(name).TryGet(out Refusal reason))
            {
                return new WinAnswer.Refused(reason);
            }

            answer.Report(RefusalMember, "names no refusal");
            return null;
        }
    }
}
