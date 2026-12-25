using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// What the phone notes of the play data it sends (<see cref="StatisticsBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-statistics", "formatVersion": 1, "player": "5a1f…",
    ///   "sent": [ { "batch": "5a1f…-3-1798022400", "events": 42 } ]
    /// }
    /// </code>
    /// A book that names nobody has no "player" and an empty "sent". Reading is strict: a text that holds anything else is no
    /// book.
    /// </summary>
    public static class StatisticsBookJson
    {
        public const string Format = "covered-lot-statistics";
        public const int FormatVersion = 1;

        private const string PlayerMember = "player";
        private const string SentMember = "sent";
        private const string BatchMember = "batch";
        private const string EventsMember = "events";

        public static string Write(StatisticsBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            if (book.Player.TryGet(out TesterId player))
            {
                members.Add(new JsonMember(PlayerMember, new JsonString(player.Text)));
            }

            members.Add(new JsonMember(SentMember, BookJson.ArrayOf(book.Sent, sent => new JsonObject(new[]
            {
                new JsonMember(BatchMember, new JsonString(sent.Batch)),
                new JsonMember(EventsMember, new JsonInteger(sent.Count)),
            }))));
            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<StatisticsBook> Read(string text) => BookJson.Read<StatisticsBook>(text, Format, FormatVersion, BookOf);

        private static StatisticsBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            Option<TesterId> player = PlayerIn(root);
            var sent = new List<SentEvents>();
            JsonArray? array = root.RequiredArray(SentMember);
            for (int index = 0; array != null && index < array.Items.Count; index++)
            {
                if (SentIn(array.Items[index], JsonPath.Index(root.PathOf(SentMember), index), problems) is SentEvents one)
                {
                    sent.Add(one);
                }
            }

            bool isOfAPlayer = player.HasValue || sent.Count == 0;
            bool isEachOnce = sent.Select(one => one.Batch).Distinct().Count() == sent.Count;
            if (sent.Count > StatisticsBook.MostSessions || !isOfAPlayer || !isEachOnce)
            {
                root.Report(SentMember, "is not a player's last sessions, each once");
            }

            return problems.Count == 0 ? new StatisticsBook(player, ReadOnlyArray.CopyOf(sent.ToArray())) : null;
        }

        /// <summary>The player's id; None when the book names nobody, and after reporting an id that does not read.</summary>
        private static Option<TesterId> PlayerIn(JsonFields root)
        {
            if (root.Optional(PlayerMember) is null || !(root.RequiredString(PlayerMember) is string text))
            {
                return Option.None<TesterId>();
            }

            Option<TesterId> player = TesterId.Parse(text);
            if (!player.HasValue)
            {
                root.Report(PlayerMember, "is not an id");
            }

            return player;
        }

        private static SentEvents? SentIn(JsonValue value, string path, List<FileProblem> problems)
        {
            if (!(JsonFields.Of(value, path, problems) is JsonFields fields))
            {
                return null;
            }

            string? batch = fields.RequiredString(BatchMember);
            long? events = fields.RequiredInteger(EventsMember, 1, int.MaxValue);
            fields.RejectUnknownFields();
            if (batch != null && batch.Length == 0)
            {
                fields.Report(BatchMember, "names no batch");
            }

            return !string.IsNullOrEmpty(batch) && events != null ? new SentEvents(batch, (int)events.Value) : null;
        }
    }
}
