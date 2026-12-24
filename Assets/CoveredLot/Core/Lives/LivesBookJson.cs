using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Records;
using SharedClient;

namespace CoveredLot.Core.Lives
{
    /// <summary>
    /// What the phone keeps of the player's lives (<see cref="LivesBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-lives", "formatVersion": 1,
    ///   "held": 4, "nextAt": 1798022400, "begun": "campaign-jam-0033", "ads": { "day": "2026-12-23", "watched": 2 }
    /// }
    /// </code>
    /// "nextAt", when the next life comes back, is in seconds since 1970-01-01 UTC, and is there while the player holds fewer
    /// than the most. A player who has begun no level has no "begun", and one who has watched no ad for a life no "ads".
    /// Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class LivesBookJson
    {
        public const string Format = "covered-lot-lives";
        public const int FormatVersion = 1;

        private const string HeldMember = "held";
        private const string NextAtMember = "nextAt";
        private const string BegunMember = "begun";
        private const string AdsMember = "ads";
        private const string DayMember = "day";
        private const string WatchedMember = "watched";

        public static string Write(LivesBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            members.Add(new JsonMember(HeldMember, new JsonInteger(book.Lives.Held)));
            if (book.Lives.NextAt.TryGet(out UtcInstant next))
            {
                members.Add(new JsonMember(NextAtMember, new JsonInteger(next.UnixSeconds)));
            }

            if (book.Begun.TryGet(out LevelId begun))
            {
                members.Add(new JsonMember(BegunMember, new JsonString(begun.Value)));
            }

            if (book.Ads.TryGet(out DayAdCount ads))
            {
                members.Add(new JsonMember(AdsMember, new JsonObject(new[]
                {
                    new JsonMember(DayMember, new JsonString(DailyLevel.KeyOf(ads.Day))),
                    new JsonMember(WatchedMember, new JsonInteger(ads.Ads.Value)),
                })));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<LivesBook> Read(string text) => BookJson.Read<LivesBook>(text, Format, FormatVersion, BookOf);

        private static LivesBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            LifeCounter? lives = LivesIn(root);
            bool begunReads = BegunIn(root, out Option<LevelId> begun);
            bool adsRead = AdsIn(root, problems, out Option<DayAdCount> ads);
            return lives != null && begunReads && adsRead ? new LivesBook(lives, begun, ads) : null;
        }

        /// <summary>The lives held, with the time of the next while they are fewer than the most; null after reporting why they do not read.</summary>
        private static LifeCounter? LivesIn(JsonFields root)
        {
            if (!(root.RequiredInteger(HeldMember, 0, LifeCounter.Most) is long held))
            {
                return null;
            }

            if (held < LifeCounter.Most)
            {
                return root.RequiredInteger(NextAtMember, 0, long.MaxValue) is long next ? LifeCounter.Refilling((int)held, new UtcInstant(next)) : null;
            }

            if (root.Optional(NextAtMember) != null)
            {
                root.Report(NextAtMember, "is there with every life held");
                return null;
            }

            return LifeCounter.Full;
        }

        /// <summary>Whether the level begun last reads: none, or its id; false after reporting why not.</summary>
        private static bool BegunIn(JsonFields root, out Option<LevelId> begun)
        {
            begun = Option.None<LevelId>();
            if (root.Optional(BegunMember) == null)
            {
                return true;
            }

            if (!(root.RequiredString(BegunMember) is string id))
            {
                return false;
            }

            begun = LevelId.Parse(id);
            if (!begun.HasValue)
            {
                root.Report(BegunMember, "is no level's id");
            }

            return begun.HasValue;
        }

        /// <summary>Whether the ads read: none, or a day's and how many; false after reporting why not.</summary>
        private static bool AdsIn(JsonFields root, List<FileProblem> problems, out Option<DayAdCount> ads)
        {
            ads = Option.None<DayAdCount>();
            if (!(root.Optional(AdsMember) is JsonValue value))
            {
                return true;
            }

            if (!(JsonFields.Of(value, root.PathOf(AdsMember), problems) is JsonFields fields))
            {
                return false;
            }

            string? key = fields.RequiredString(DayMember);
            long? watched = fields.RequiredInteger(WatchedMember, 1, int.MaxValue);
            fields.RejectUnknownFields();
            if (key == null || watched == null)
            {
                return false;
            }

            if (!DailyLevel.DayOf(key).TryGet(out UtcDay day))
            {
                fields.Report(DayMember, "is no day");
                return false;
            }

            ads = Option.Some(new DayAdCount(day, new AdCount((int)watched.Value)));
            return true;
        }
    }
}
