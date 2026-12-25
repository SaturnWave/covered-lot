using System.Linq;
using CoveredLot.Core.Progress;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The answer to GetProgress and to KeepProgress on the wire (docs/play-games.md), spelt here once for both ends:
    /// <c>{"copy":"…","name":[12,345],"sign":"snail"}</c>. "copy" is the copy in its own text (<see cref="ProgressCopyJson"/>), left
    /// out while the server keeps none; "name" and "sign" are the player's badge, left out while they have none.
    /// </summary>
    public static class ProgressAnswerJson
    {
        public const string CopyMember = "copy";

        public const string NameMember = LeagueAnswerJson.NameMember;

        public const string SignMember = LeagueAnswerJson.SignMember;

        /// <summary>
        /// The answer in Cloud Code's reply, or every problem found, each with its path. A copy that does not read is a problem that
        /// names the places of its faults, not what stands there.
        /// </summary>
        public static FileLoadResult<ProgressAnswer> Read(string reply) => ModuleReply.Read(reply, AnswerOf);

        private static ProgressAnswer? AnswerOf(JsonFields answer)
        {
            bool isCopyRead = TryReadCopy(answer, out Option<ProgressCopy> copy);
            bool isBadgeRead = TryReadBadge(answer, out Option<PlayerBadge> badge);
            answer.RejectUnknownFields();
            return isCopyRead && isBadgeRead ? new ProgressAnswer(copy, badge) : null;
        }

        /// <summary>Whether the copy reads, None where the answer holds none; false after reporting why not.</summary>
        private static bool TryReadCopy(JsonFields answer, out Option<ProgressCopy> copy)
        {
            copy = Option.None<ProgressCopy>();
            if (answer.Optional(CopyMember) == null)
            {
                return true;
            }

            string? text = answer.RequiredString(CopyMember);
            if (text == null)
            {
                return false;
            }

            FileLoadResult<ProgressCopy> read = ProgressCopyJson.Read(text);
            switch (read)
            {
                case FileLoadResult<ProgressCopy>.Loaded loaded:
                    copy = Option.Some(loaded.Value);
                    return true;
                case FileLoadResult<ProgressCopy>.Invalid invalid:
                    answer.Report(CopyMember, "does not read at " + string.Join(", ", invalid.Problems.Select(problem => problem.Path).ToArray()));
                    return false;
                default:
                    throw new UnknownEngineCaseException(read);
            }
        }

        /// <summary>Whether the badge reads, None where the answer holds no name; false after reporting why not.</summary>
        private static bool TryReadBadge(JsonFields answer, out Option<PlayerBadge> badge)
        {
            if (answer.Optional(NameMember) == null)
            {
                badge = Option.None<PlayerBadge>();
                return true;
            }

            badge = AnswerFields.BadgeIn(answer, NameMember, SignMember);
            return badge.HasValue;
        }
    }
}
