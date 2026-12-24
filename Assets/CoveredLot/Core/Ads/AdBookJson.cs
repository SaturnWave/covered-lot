using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;

namespace CoveredLot.Core.Ads
{
    /// <summary>
    /// What the phone keeps for the ads between levels (<see cref="AdBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-ads", "formatVersion": 1, "firstLaunch": 1797768000,
    ///   "lastAd": { "openedAt": 1798022400, "wonSince": 2, "thatDay": 3 }, "lastRewardedAd": 1798020000
    /// }
    /// </code>
    /// The moments are in seconds since 1970-01-01 UTC. A player who has seen no ad between levels has no "lastAd", and one who
    /// has watched no rewarded ad no "lastRewardedAd". Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class AdBookJson
    {
        public const string Format = "covered-lot-ads";
        public const int FormatVersion = 1;

        private const string FirstLaunchMember = "firstLaunch";
        private const string LastAdMember = "lastAd";
        private const string OpenedAtMember = "openedAt";
        private const string WonSinceMember = "wonSince";
        private const string ThatDayMember = "thatDay";
        private const string LastRewardedAdMember = "lastRewardedAd";

        public static string Write(AdBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(FirstLaunchMember, new JsonInteger(book.FirstLaunch.UnixSeconds)));
            if (book.Last.TryGet(out LastAd? last))
            {
                members.Add(new JsonMember(LastAdMember, new JsonObject(new[]
                {
                    new JsonMember(OpenedAtMember, new JsonInteger(last.OpenedAt.UnixSeconds)),
                    new JsonMember(WonSinceMember, new JsonInteger(last.LevelsWonSince.Value)),
                    new JsonMember(ThatDayMember, new JsonInteger(last.ThatDay.Value)),
                })));
            }

            if (book.LastRewarded.TryGet(out UtcInstant rewarded))
            {
                members.Add(new JsonMember(LastRewardedAdMember, new JsonInteger(rewarded.UnixSeconds)));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<AdBook> Read(string text) => BookJson.Read<AdBook>(text, Format, FormatVersion, BookOf);

        private static AdBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            long? firstLaunch = root.RequiredInteger(FirstLaunchMember, 0, long.MaxValue);
            bool lastReads = LastAdIn(root, problems, out Option<LastAd> last);
            bool rewardedReads = BookJson.OptionalMomentIn(root, LastRewardedAdMember, out Option<UtcInstant> rewarded);
            return firstLaunch != null && lastReads && rewardedReads ? new AdBook(new UtcInstant(firstLaunch.Value), last, rewarded) : null;
        }

        /// <summary>Whether the last ad reads: none, or its time and counts; false after reporting why not.</summary>
        private static bool LastAdIn(JsonFields root, List<FileProblem> problems, out Option<LastAd> last)
        {
            last = Option.None<LastAd>();
            if (!(root.Optional(LastAdMember) is JsonValue value))
            {
                return true;
            }

            if (!(JsonFields.Of(value, root.PathOf(LastAdMember), problems) is JsonFields fields))
            {
                return false;
            }

            long? openedAt = fields.RequiredInteger(OpenedAtMember, 0, long.MaxValue);
            long? wonSince = fields.RequiredInteger(WonSinceMember, 0, int.MaxValue);
            long? thatDay = fields.RequiredInteger(ThatDayMember, 1, int.MaxValue);
            fields.RejectUnknownFields();
            if (openedAt == null || wonSince == null || thatDay == null)
            {
                return false;
            }

            last = Option.Some(new LastAd(new UtcInstant(openedAt.Value), new WonLevelCount((int)wonSince.Value), new InterstitialCount((int)thatDay.Value)));
            return true;
        }
    }
}
