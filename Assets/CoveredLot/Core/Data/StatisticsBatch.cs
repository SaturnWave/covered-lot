using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// A game session's play data as the outbox hands it over (<see cref="PendingWrite"/>, whose body is an
    /// <see cref="Envelope"/>), for the statistics: whose it is, the build they played, and the events in the order they
    /// happened. Immutable.
    /// </summary>
    internal sealed class StatisticsBatch
    {
        private const string PlayerMember = "tester";
        private const string BuildMember = "build";
        private const string EventsMember = "events";

        private StatisticsBatch(string key, TesterId player, string build, ReadOnlyArray<JsonObject> events)
        {
            Key = key;
            Player = player;
            Build = build;
            Events = events;
        }

        /// <summary>What no two batches have alike (<see cref="OutboxBatch.Key"/>).</summary>
        internal string Key { get; }

        internal TesterId Player { get; }

        internal string Build { get; }

        /// <summary>Each as <see cref="AnalyticsEvent.Json"/>.</summary>
        internal ReadOnlyArray<JsonObject> Events { get; }

        /// <summary>What the write holds. The game's own outbox made it, so one without an envelope is a fault in the game, and throws.</summary>
        internal static StatisticsBatch Of(PendingWrite write)
        {
            var problems = new List<FileProblem>();
            if (JsonReader.Parse(write.Body) is JsonParseResult.Parsed parsed
                && JsonFields.Of(parsed.Value, "$", problems) is JsonFields envelope
                && TesterId.Parse(envelope.RequiredString(PlayerMember) ?? string.Empty).TryGet(out TesterId player)
                && envelope.RequiredString(BuildMember) is string build
                && envelope.RequiredArray(EventsMember) is JsonArray events)
            {
                return new StatisticsBatch(write.Key, player, build, ReadOnlyArray.CopyOf(events.Items.Cast<JsonObject>().ToArray()));
            }

            throw new ArgumentException("The write holds no envelope.", nameof(write));
        }
    }
}
