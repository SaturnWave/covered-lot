using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Core.Data;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;
using static CoveredLot.Core.Tests.Support.ScriptedStatistics;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// tools/statistics-events.txt, from which the events are made in Unity's dashboard, names every event of the game's own
    /// that can go there, with every parameter it can have and its type: Unity drops an event it does not know.
    /// </summary>
    public sealed class StatisticsEventsTests
    {
        private const string List = "tools/statistics-events.txt";

        /// <summary>The names that Unity keeps for itself, of those that the shared schema uses.</summary>
        private static readonly string[] UnitysNames = { "mode", "set", "source", "grant" };

        [Fact]
        public void The_list_names_every_event_and_parameter_that_can_be_sent()
        {
            string[] listed = File.ReadAllLines(RepositoryLayout.FullPath(List)).Where(line => line.Length > 0 && line[0] != '#').ToArray();

            Assert.Equal(string.Join("\n", LinesOf(SentOfEverything())), string.Join("\n", listed));
        }

        [Fact]
        public void Every_name_is_one_that_Unity_takes()
        {
            string[] names = LinesOf(SentOfEverything()).Select(line => line.TrimStart().Split(' ')[0]).Distinct().ToArray();

            Assert.All(names, name => Assert.Matches("^[a-z][a-z0-9_]*$", name));
            Assert.Empty(names.Intersect(UnitysNames));
        }

        /// <summary>One of each event of the schema, with every field it can have, as it goes to the statistics; Unity's own left out.</summary>
        private static IReadOnlyList<JsonObject> SentOfEverything()
        {
            AnalyticsEvent[] all = Everything();
            Assert.Equal(Enum.GetValues<EventName>(), all.Select(one => one.Name).Order());
            Outbox outbox = all.Aggregate(
                Outbox.Empty.Opened(new GameSessionNumber(1), new EnvelopeHeader(GameKind.Jam, Build, Tester, Sending.Notice, Sending.At), At(0)),
                (before, one) => before.WithEvent(one));
            var statistics = new ScriptedStatistics();
            new StatisticsSink(statistics, new MemoryStatisticsBooks(), "1.0.0", () => At(1))
                .Write(Parsed(outbox.StartWrite(At(1), PlayData.SharedWritesPerDay)).Write, _ => { });
            return statistics.LastEvents.Where(sent => sent.Find("eventVersion") is null && !NameOf(sent).Any(char.IsUpper)).ToList();
        }

        private static AnalyticsEvent[] Everything()
        {
            Assert.True(ShippedCatalogue.Listed()
                .First(level => level.Entry.HasCovers && level.Presentation.Grade.Deduction.HasValue && level.Presentation.Grade.Plan.PeakPar.HasValue)
                .Entry.Listing.TryGet(out var level));
            Option<GoldPrice> price = Option.Some(new GoldPrice(new Gold(50), new RealMoneyLabel.GoldNotSold()));
            var once = new AdCount(1);
            var cost = new Money(new CurrencyCode("USD"), 499);
            var caps = new InterstitialCapState(
                SinceAccountCreated: Option.None<Duration>(), SinceFirstLaunch: Duration.FromDays(9),
                LastInterstitial: Option.Some(new SinceLastInterstitial(Duration.FromMinutes(6), new WonLevelCount(4))),
                SinceLastPurchase: Option.None<Duration>(), SinceLastRewardedAd: Option.None<Duration>(),
                InterstitialsThisUtcDay: new InterstitialCount(1), RewardedAdsThisUtcDay: once);
            return new[]
            {
                AnalyticsEvents.SessionStart(At(0)),
                AnalyticsEvents.LevelStart(At(1), GameKind.Jam, PlayMode.Campaign, level.Reference, level.PackVersion, new AttemptIndex(1), LevelSet.Clue, level.Grade),
                AnalyticsEvents.LevelEnd(At(2), EndedBy.Won, new MoveCount(14), new ElapsedMs(9_000), new ParStars(3), SpareUse.Used, new Gold(25)),
                AnalyticsEvents.FailDetail(At(3), new NearMiss.Yes(new MoveCount(2)), RewindReach.Winnable, FailKind.SlotsFull, Option.Some<FailCause>(new FailCause.Capacity(new MoveCount(1))), new PerMille(700)),
                AnalyticsEvents.Stall(At(4)),
                AnalyticsEvents.OfferShown(At(5), GameKind.Jam, PaidOption.SpareForGold, price, new Gold(70), new OfferCount(1)),
                AnalyticsEvents.OfferResult(At(6), GameKind.Jam, PaidOption.RewindForGold, price, new Gold(70), new OfferCount(1), new OfferChoice.RewindAccepted(new MoveCount(3))),
                AnalyticsEvents.SelfBlame(At(7), SelfBlameAnswer.MyMistake, new PerMille(100)),
                AnalyticsEvents.PencilMarks(At(8), new MarkCount(4)),
                AnalyticsEvents.InsightUsed(At(9), InsightUse.Used),
                AnalyticsEvents.GoldChange(At(10), GoldSource.Win, amount: new Gold(25), balance: new Gold(95)),
                AnalyticsEvents.AdRewarded(At(11), AdGrant.Rewind, new RewardedAdCapState(FirstGame.Completed, once, once, once)),
                AnalyticsEvents.IapPurchase(At(12), new ProductId("gold_medium"), cost),
                AnalyticsEvents.InterstitialShown(At(13), PlayMode.Campaign, level.Reference.Level, caps),
                AnalyticsEvents.RemoveAdsPurchased(At(14), cost),
                AnalyticsEvents.GameError(At(15), Parsed(ErrorType.Parse("NullReferenceException")), "Lot.Draw ()", Build),
                AnalyticsEvents.SessionEnd(At(16), new Gold(25), new Gold(50)),
            };
        }

        /// <summary>The events as the list writes them: each one's name, then its parameters with their types, all by the alphabet.</summary>
        private static IEnumerable<string> LinesOf(IEnumerable<JsonObject> events) => events
            .OrderBy(NameOf, StringComparer.Ordinal)
            .SelectMany(sent => ParametersOf(sent).Members
                .OrderBy(member => member.Name, StringComparer.Ordinal)
                .Select(member => "  " + member.Name + " " + TypeOf(member.Value))
                .Prepend(NameOf(sent)));

        private static string TypeOf(JsonValue value) => value switch
        {
            JsonString => "string",
            JsonInteger => "int",
            JsonBoolean => "bool",
            _ => value.KindName,
        };
    }
}
