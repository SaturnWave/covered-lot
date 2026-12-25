using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Data;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleMeta;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;
using static CoveredLot.Core.Tests.Support.ScriptedStatistics;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Unity's statistics as the place where the play data of a player who shares it goes (Q112): the form they take it in,
    /// each event once and under an id of its own, nothing held back by what they can't read, one player at a time, and all
    /// of a player's deleted once they stop.
    /// </summary>
    public sealed class StatisticsSinkTests
    {
        private static readonly GameSessionNumber First = new(1);

        private readonly ScriptedStatistics _statistics = new();
        private readonly MemoryStatisticsBooks _books = new();

        [Fact]
        public void A_sessions_start_goes_as_the_events_they_count_players_and_sessions_by()
        {
            Write(Opened(First).WithEvent(AnalyticsEvents.SessionStart(At(0))), SinkResult.Done);
            IReadOnlyList<JsonObject> first = _statistics.LastEvents;
            Write(Opened(new GameSessionNumber(2)).WithEvent(AnalyticsEvents.SessionStart(At(9))), SinkResult.Done);

            Assert.Equal(new[] { "newPlayer", "gameStarted", "clientDevice" }, first.Select(NameOf));
            Assert.Equal(new[] { "gameStarted", "clientDevice" }, _statistics.LastEvents.Select(NameOf));
            Assert.All(first, sent => Assert.Equal(
                "{\"clientVersion\":\"0.12.0\",\"platform\":\"ANDROID\",\"sdkMethod\":\"covered-lot\"}",
                JsonWriter.Canonical(ParametersOf(sent))));
            Assert.All(first, sent => Assert.Equal("K7Q2MU", TextIn(sent, "userID")));
        }

        [Fact]
        public void An_event_says_what_it_is_whose_when_and_with_all_its_fields_on_one_level()
        {
            var at = new UtcInstant(new DateTimeOffset(2028, 2, 29, 7, 5, 9, TimeSpan.Zero).ToUnixTimeSeconds());
            ListedLevel level = ALevelWithEveryGrade();
            Outbox outbox = Opened(First).WithEvent(StartOf(level, at));

            Write(outbox, SinkResult.Done);
            JsonObject sent = Assert.Single(_statistics.LastEvents);
            JsonObject parameters = ParametersOf(sent);

            Assert.Equal(new[] { "eventName", "eventParams", "eventTimestamp", "eventUUID", "sessionID", "userID" }, sent.Members.Select(member => member.Name).Order(StringComparer.Ordinal));
            Assert.Equal("level_start", NameOf(sent));
            Assert.Equal("2028-02-29 07:05:09.000", TextIn(sent, "eventTimestamp"));
            Assert.Equal("campaign", TextIn(parameters, "play_mode"));
            Assert.Equal("clue", TextIn(parameters, "level_set"));
            Assert.Equal(level.Presentation.Grade.Plan.Par.Value.ToString(CultureInfo.InvariantCulture), Field(parameters, "plan_par"));
            Assert.StartsWith("D", TextIn(parameters, "deduction_rung"), StringComparison.Ordinal);
            Assert.DoesNotContain(parameters.Members, member => member.Value is JsonObject || member.Name is "game" or "mode" or "set" or "event" or "client_time_s");
        }

        [Fact]
        public void An_attempts_events_say_which_attempt_they_are_of_and_the_others_do_not()
        {
            ListedLevel level = ALevelWithEveryGrade();
            Outbox outbox = Opened(First)
                .WithEvent(AnalyticsEvents.Stall(At(1)))
                .WithEvent(StartOf(level, At(2)))
                .WithEvent(AnalyticsEvents.Stall(At(3)))
                .WithEvent(AnalyticsEvents.GoldChange(At(4), GoldSource.Win, amount: new Gold(20), balance: new Gold(70)));

            Write(outbox, SinkResult.Done);
            JsonObject[] parameters = _statistics.LastEvents.Select(ParametersOf).ToArray();

            Assert.Empty(parameters[0].Members);
            Assert.Equal(new[] { "attempt_index", "level_id", "pack_version", "play_mode" }, parameters[2].Members.Select(member => member.Name).Order(StringComparer.Ordinal));
            Assert.Equal(TextIn(parameters[1], "level_id"), TextIn(parameters[2], "level_id"));
            Assert.Equal("{\"amount\":20,\"balance\":70,\"gold_source\":\"win\"}", JsonWriter.Canonical(parameters[3]));
        }

        [Fact]
        public void Each_event_goes_once_though_every_write_holds_the_whole_session()
        {
            ListedLevel level = ALevelWithEveryGrade();
            Outbox outbox = Opened(First).WithEvent(AnalyticsEvents.SessionStart(At(0))).WithEvent(StartOf(level, At(1)));

            outbox = Write(outbox, SinkResult.Done);
            outbox = Write(outbox.WithEvent(AnalyticsEvents.Stall(At(30))), SinkResult.Done);
            JsonObject stall = Assert.Single(_statistics.LastEvents);
            Write(outbox.WithRecord("{\"a\":1}"), SinkResult.Done);

            Assert.Equal("stall", NameOf(stall));
            Assert.Equal(level.Entry.Listing.TryGet(out var listing) ? listing.Reference.Level.Value : "none", TextIn(ParametersOf(stall), "level_id"));
            Assert.Equal(2, _statistics.Bodies.Count);
        }

        [Theory]
        [InlineData(StatisticsAnswer.NoAnswer, SinkResult.Unreachable)]
        [InlineData(StatisticsAnswer.Refused, SinkResult.Refused)]
        public void What_did_not_arrive_goes_again_under_the_same_ids(StatisticsAnswer answer, SinkResult result)
        {
            Outbox outbox = Opened(First).WithEvent(AnalyticsEvents.SessionStart(At(0))).WithEvent(AnalyticsEvents.Stall(At(1)));
            _statistics.Answer = answer;
            outbox = Write(outbox, result);
            string lost = _statistics.Bodies[0];
            _statistics.Answer = StatisticsAnswer.Taken;
            Write(outbox, SinkResult.Done);
            string[] ids = EventsOf(lost).Select(sent => TextIn(sent, "eventUUID")).ToArray();

            Assert.Equal(lost, _statistics.Bodies[1]);
            Assert.Equal(ids.Length, ids.Distinct().Count());
            Assert.All(ids, id => Assert.True(Guid.TryParseExact(id, "D", out _), id));
        }

        [Fact]
        public void Two_sessions_have_other_ids_and_one_has_the_same_for_all_its_events()
        {
            Write(Opened(First).WithEvent(AnalyticsEvents.Stall(At(1))).WithEvent(AnalyticsEvents.Stall(At(1))), SinkResult.Done);
            Write(Opened(new GameSessionNumber(2)).WithEvent(AnalyticsEvents.Stall(At(1))), SinkResult.Done);
            JsonObject[] sent = _statistics.Bodies.SelectMany(EventsOf).ToArray();

            Assert.Equal(TextIn(sent[0], "sessionID"), TextIn(sent[1], "sessionID"));
            Assert.NotEqual(TextIn(sent[0], "sessionID"), TextIn(sent[2], "sessionID"));
            Assert.Equal(3, sent.Select(one => TextIn(one, "eventUUID")).Distinct().Count());
        }

        [Fact]
        public void What_they_cannot_read_holds_nothing_back()
        {
            _statistics.Answer = StatisticsAnswer.NotUnderstood;
            Outbox outbox = Write(Opened(First).WithEvent(AnalyticsEvents.Stall(At(1))), SinkResult.Done);
            _statistics.Answer = StatisticsAnswer.Taken;
            Write(outbox.WithEvent(AnalyticsEvents.PencilMarks(At(2), new MarkCount(4))), SinkResult.Done);

            Assert.Equal("pencil_marks", NameOf(Assert.Single(_statistics.LastEvents)));
        }

        [Fact]
        public void A_long_session_goes_a_few_hundred_events_at_a_time_and_on_from_where_it_broke_off()
        {
            Outbox outbox = Opened(First);
            foreach (int second in Enumerable.Range(0, StatisticsSink.MostEventsAtOnce + 2))
            {
                outbox = outbox.WithEvent(AnalyticsEvents.Stall(At(second)));
            }

            _statistics.HoldsAnswers = true;
            StartedWrite started = Parsed(outbox.StartWrite(At(9_000), PlayData.SharedWritesPerDay));
            var results = new List<SinkResult>();
            Sink().Write(started.Write, results.Add);
            _statistics.LetTheAnswerCome();
            Assert.Empty(results);
            _statistics.Answer = StatisticsAnswer.NoAnswer;
            _statistics.LetTheAnswerCome();

            Assert.Equal(new[] { StatisticsSink.MostEventsAtOnce, 2 }, _statistics.Bodies.Select(body => EventsOf(body).Count).ToArray());
            Assert.Equal(new[] { SinkResult.Done }, results);
            Assert.Equal(StatisticsSink.MostEventsAtOnce + 2, Parsed(_books.Read()).CountOf(started.Write.Key));
        }

        [Fact]
        public void The_player_is_noted_before_the_first_event_leaves()
        {
            _statistics.HoldsAnswers = true;

            Sink().Write(Parsed(Opened(First).WithEvent(AnalyticsEvents.Stall(At(1))).StartWrite(At(2), PlayData.SharedWritesPerDay)).Write, _ => { });

            Assert.Equal(Option.Some(Tester), Parsed(_books.Read()).Player);
            Assert.True(Sink().HoldsAnyoneBut(Option.None<TesterId>()));
            Assert.False(Sink().HoldsAnyoneBut(Option.Some(Tester)));
        }

        [Fact]
        public void All_of_a_players_is_deleted_by_one_event_under_their_id_and_the_phone_forgets_them()
        {
            Write(Opened(First).WithEvent(AnalyticsEvents.Stall(At(1))), SinkResult.Done);

            Assert.Equal(SinkResult.Done, Delete());
            JsonObject sent = Assert.Single(_statistics.LastEvents);

            Assert.Equal("ddnaForgetMe", NameOf(sent));
            Assert.Equal("K7Q2MU", TextIn(sent, "userID"));
            Assert.Equal("{\"clientVersion\":\"1.0.0\",\"sdkMethod\":\"covered-lot\"}", JsonWriter.Canonical(ParametersOf(sent)));
            Assert.Null(sent.Find("sessionID"));
            Assert.False(Parsed(_books.Read()).Player.HasValue);
            Assert.False(Sink().HoldsAnyoneBut(Option.None<TesterId>()));
        }

        [Theory]
        [InlineData(StatisticsAnswer.NoAnswer, SinkResult.Unreachable)]
        [InlineData(StatisticsAnswer.Refused, SinkResult.Refused)]
        [InlineData(StatisticsAnswer.NotUnderstood, SinkResult.Refused)]
        public void A_deletion_that_was_not_taken_is_still_owed(StatisticsAnswer answer, SinkResult result)
        {
            Write(Opened(First).WithEvent(AnalyticsEvents.Stall(At(1))), SinkResult.Done);
            _statistics.Answer = answer;

            Assert.Equal(result, Delete());
            Assert.True(Sink().HoldsAnyoneBut(Option.None<TesterId>()));

            _statistics.Answer = StatisticsAnswer.Taken;
            Assert.Equal(SinkResult.Done, Delete());
        }

        [Fact]
        public void Without_a_player_there_is_nothing_to_delete()
        {
            Assert.Equal(SinkResult.Done, Delete());

            Assert.Empty(_statistics.Bodies);
            Assert.False(Sink().HoldsAnyoneBut(Option.None<TesterId>()));
        }

        [Fact]
        public void Nobody_elses_goes_before_the_one_befores_is_deleted()
        {
            var another = new EnvelopeHeader(GameKind.Jam, Build, Parsed(TesterId.Parse("another")), Sending.Notice, Sending.At);
            Outbox theirs = Outbox.Empty.Opened(First, another, At(0)).WithEvent(AnalyticsEvents.SessionStart(At(0)));
            Write(Opened(First).WithEvent(AnalyticsEvents.Stall(At(1))), SinkResult.Done);

            theirs = Write(theirs, SinkResult.Refused);
            Assert.Single(_statistics.Bodies);
            Delete();
            Write(theirs, SinkResult.Done);

            Assert.Equal(new[] { "newPlayer", "gameStarted", "clientDevice" }, _statistics.LastEvents.Select(NameOf));
            Assert.All(_statistics.LastEvents, sent => Assert.Equal("another", TextIn(sent, "userID")));
        }

        private static Outbox Opened(GameSessionNumber session) =>
            Outbox.Empty.Opened(session, new EnvelopeHeader(GameKind.Jam, Build, Tester, Sending.Notice, Sending.At), At(0));

        /// <summary>A level with covers and with every grade there is.</summary>
        private static ListedLevel ALevelWithEveryGrade() => ShippedCatalogue.Listed().First(level =>
            level.Entry.HasCovers && level.Presentation.Grade.Deduction.HasValue && level.Presentation.Grade.Plan.PeakPar.HasValue);

        private static AnalyticsEvent StartOf(ListedLevel level, UtcInstant at)
        {
            Assert.True(level.Entry.Listing.TryGet(out var listing));
            return AnalyticsEvents.LevelStart(at, GameKind.Jam, PlayMode.Campaign, listing.Reference, listing.PackVersion, new AttemptIndex(2), LevelSet.Clue, listing.Grade);
        }

        /// <summary>The statistics as the game finds them after a start: only the book tells it what was sent before.</summary>
        private StatisticsSink Sink() => new(_statistics, _books, "1.0.0", () => At(100_000));

        /// <summary>Writes the outbox's oldest batch, with this result, and gives the outbox after it.</summary>
        private Outbox Write(Outbox outbox, SinkResult expected)
        {
            StartedWrite started = Parsed(outbox.StartWrite(At(10_000), PlayData.SharedWritesPerDay));
            var results = new List<SinkResult>();
            Sink().Write(started.Write, results.Add);
            Assert.Equal(expected, Assert.Single(results));
            return started.Outbox.Reported(started.Write, expected);
        }

        private SinkResult Delete()
        {
            var results = new List<SinkResult>();
            Sink().DeleteEverything(results.Add);
            return Assert.Single(results);
        }
    }
}
