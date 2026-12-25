using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Data;
using PuzzleCore;
using PuzzleCore.Json;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>Unity's statistics as a test sets them: every body they were sent, and what they make of it.</summary>
    internal sealed class ScriptedStatistics : IStatisticsServer
    {
        private Action _answers = () => { };

        public List<string> Bodies { get; } = new();

        public StatisticsAnswer Answer { get; set; } = StatisticsAnswer.Taken;

        /// <summary>Whether an answer waits for <see cref="LetTheAnswerCome"/>.</summary>
        public bool HoldsAnswers { get; set; }

        /// <summary>The events of the body sent last.</summary>
        public IReadOnlyList<JsonObject> LastEvents => EventsOf(Bodies[^1]);

        public void Post(string body, Action<StatisticsAnswer> answered)
        {
            Bodies.Add(body);
            StatisticsAnswer answer = Answer;
            if (HoldsAnswers)
            {
                _answers = () => answered(answer);
            }
            else
            {
                answered(answer);
            }
        }

        public void LetTheAnswerCome()
        {
            Action answers = _answers;
            _answers = () => { };
            answers();
        }

        /// <summary>The events in a body, in their order.</summary>
        public static IReadOnlyList<JsonObject> EventsOf(string body)
        {
            JsonObject root = Assert.IsType<JsonObject>(Assert.IsType<JsonParseResult.Parsed>(JsonReader.Parse(body)).Value);
            Assert.Equal("eventList", Assert.Single(root.Members).Name);
            return Assert.IsType<JsonArray>(root.Members[0].Value).Items.Cast<JsonObject>().ToList();
        }

        public static string NameOf(JsonObject sent) => TextIn(sent, "eventName");

        public static JsonObject ParametersOf(JsonObject sent) =>
            sent.Find("eventParams") as JsonObject ?? throw new XunitException("An event has no parameters: " + JsonWriter.Canonical(sent));

        public static string TextIn(JsonObject json, string member) =>
            json.Find(member) is JsonString text ? text.Value : throw new XunitException("No text " + member + " in " + JsonWriter.Canonical(json));
    }

    /// <summary>The phone's note of the play data it sent, in memory, kept as the text a phone keeps.</summary>
    internal sealed class MemoryStatisticsBooks : IStatisticsBooks
    {
        public List<string> Written { get; } = new();

        public Option<StatisticsBook> Read() => Written.Count == 0
            ? Option.None<StatisticsBook>()
            : Option.Some(Assert.IsType<FileLoadResult<StatisticsBook>.Loaded>(StatisticsBookJson.Read(Written[^1])).Value);

        public void Write(StatisticsBook book) => Written.Add(StatisticsBookJson.Write(book));
    }
}
