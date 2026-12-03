using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Data;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;
using SharedClient.Analytics;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>The play data's samples, and readings of what the outbox keeps (P12 item 8).</summary>
    internal static class PlayDataSamples
    {
        /// <summary>The moment the samples count from, in whole seconds since 1970 UTC.</summary>
        public const long Start = 1_796_000_000;

        /// <summary>"Send my play data", chosen 100 s before <see cref="Start"/> under notice greybox-1.</summary>
        public static PlayDataConsent.Sending Sending => new PlayDataConsent.Sending(Parsed(NoticeVersion.Parse("greybox-1")), At(-100));

        public static BuildName Build => Parsed(BuildName.Parse("0.12.0"));

        public static TesterId Tester => Parsed(TesterId.Parse("K7Q2MU"));

        /// <summary>The fail's facts an end that is no fail comes with: none.</summary>
        public static Option<FailFacts> NoFail => Option.None<FailFacts>();

        /// <summary>The moment <paramref name="seconds"/> after <see cref="Start"/>.</summary>
        public static UtcInstant At(long seconds) => new UtcInstant(checked(Start + seconds));

        /// <summary>The names of the batch's events, in order.</summary>
        public static IReadOnlyList<string> Names(OutboxBatch batch) =>
            batch.Events.Select(item => item.Find(AnalyticsEvent.NameMember) is JsonString name ? name.Value : "?").ToList();

        /// <summary>The event's field, as canonical JSON.</summary>
        public static string Field(JsonObject analyticsEvent, string name) =>
            analyticsEvent.Find(name) is JsonValue value ? JsonWriter.Canonical(value) : throw new XunitException("No field " + name + ".");

        public static T Parsed<T>(Option<T> option) => option.TryGet(out T? value) ? value : throw new XunitException("Did not parse.");
    }
}
