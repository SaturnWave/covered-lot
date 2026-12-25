using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Online;
using PuzzleCore.Json;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// The play data of a player who shares it, in the form that Unity's statistics take over the web (Q112):
    /// <code>
    /// {"eventList":[{"eventName":"level_end","eventParams":{"moves":14, …},"eventTimestamp":"2026-12-25 01:20:33.000",
    ///   "eventUUID":"…","sessionID":"…","userID":"…"}]}
    /// </code>
    /// An event keeps the name and the fields that the shared schema gives it (shared-design.md §5), with three changes: a
    /// field whose name Unity keeps for itself gets another; a grade's parts stand beside the other fields, as no field there
    /// holds others; and an attempt's events say which attempt they are of, as the game's own say it by their order alone. A
    /// game session's start goes as the events by which Unity counts players and sessions. tools/statistics-events.txt lists
    /// all of the game's own that can be sent: Unity takes one only once its dashboard knows it. Each event has the same id
    /// whenever it is sent, so that Unity counts it once even when its answer was lost and the event is sent again.
    /// </summary>
    internal static class UnityEvents
    {
        /// <summary>Unity's own events: a player's first, a session's start, the device it runs on, and the wish to be forgotten.</summary>
        private const string NewPlayer = "newPlayer";
        private const string GameStarted = "gameStarted";
        private const string ClientDevice = "clientDevice";
        private const string ForgetMe = "ddnaForgetMe";

        private const string Platform = "ANDROID";

        /// <summary>What sent one of Unity's own events: with their package a call of its, here the game.</summary>
        private const string Sender = "covered-lot";

        private const int SecondsPerMinute = 60;
        private const int SecondsPerHour = 60 * SecondsPerMinute;
        private const int SecondsPerDay = 24 * SecondsPerHour;

        private static readonly string SessionStart = EventWords.Of(EventName.SessionStart);
        private static readonly string LevelStart = EventWords.Of(EventName.LevelStart);

        /// <summary>The events that follow an attempt's start and are of that attempt.</summary>
        private static readonly string[] OfAnAttempt = new[]
        {
            EventName.LevelEnd,
            EventName.FailDetail,
            EventName.Stall,
            EventName.OfferShown,
            EventName.OfferResult,
            EventName.SelfBlame,
            EventName.PencilMarks,
            EventName.InsightUsed,
        }.Select(EventWords.Of).ToArray();

        /// <summary>The members of an event that say what level_start's attempt is.</summary>
        private static readonly string[] AttemptMembers = { "level_id", "pack_version", "mode", "attempt_index" };

        /// <summary>The members that are no parameter: the two that stand beside the parameters, and the game, as the project has only one.</summary>
        private static readonly string[] NoParameters = { AnalyticsEvent.NameMember, AnalyticsEvent.TimeMember, "game" };

        /// <summary>The body that sends the batch's events from place <paramref name="from"/> up to place <paramref name="to"/>, the last not included.</summary>
        /// <param name="isPlayersFirst">Whether nothing of the player's has arrived yet: then the event of a new player goes ahead.</param>
        internal static string Of(StatisticsBatch batch, int from, int to, bool isPlayersFirst)
        {
            var sent = new List<JsonValue>();
            var attempt = Array.Empty<JsonMember>();
            for (int place = 0; place < to; place++)
            {
                JsonObject happened = batch.Events[place];
                string name = happened.Find(AnalyticsEvent.NameMember) is JsonString named ? named.Value : string.Empty;
                if (name == LevelStart)
                {
                    attempt = ParametersOf(happened.Members.Where(member => AttemptMembers.Contains(member.Name))).ToArray();
                }

                if (place < from)
                {
                    continue;
                }

                if (name == SessionStart)
                {
                    string[] starts = isPlayersFirst ? new[] { NewPlayer, GameStarted, ClientDevice } : new[] { GameStarted, ClientDevice };
                    sent.AddRange(starts.Select(start => InSession(batch, place, start, UnitysOwn(batch.Build).Append(Text("platform", Platform)))));
                }
                else
                {
                    IEnumerable<JsonMember> parameters = ParametersOf(happened.Members.Where(member => !NoParameters.Contains(member.Name)));
                    sent.Add(InSession(batch, place, name, OfAnAttempt.Contains(name) ? parameters.Concat(attempt) : parameters));
                }
            }

            return Body(sent);
        }

        /// <summary>The body that asks them to delete all they hold of the player.</summary>
        internal static string Forget(TesterId player, string build, UtcInstant at) => Body(new[]
        {
            new JsonObject(Event(ForgetMe, UnitysOwn(build), at, player, IdOf(new JsonString(player.Text), new JsonInteger(at.UnixSeconds)))),
        });

        private static string Body(IEnumerable<JsonValue> events) =>
            JsonWriter.Canonical(new JsonObject(new[] { new JsonMember("eventList", new JsonArray(events)) }));

        /// <summary>What happened at this place of the session's batch, as an event of this name.</summary>
        private static JsonObject InSession(StatisticsBatch batch, int place, string name, IEnumerable<JsonMember> parameters)
        {
            long at = batch.Events[place].Find(AnalyticsEvent.TimeMember) is JsonInteger seconds ? seconds.Value : 0;
            var key = new JsonString(batch.Key);
            return new JsonObject(Event(name, parameters, new UtcInstant(at), batch.Player, IdOf(key, new JsonInteger(place), new JsonString(name)))
                .Append(Text("sessionID", IdOf(key))));
        }

        private static IEnumerable<JsonMember> Event(string name, IEnumerable<JsonMember> parameters, UtcInstant at, TesterId player, string id) => new[]
        {
            Text("eventName", name),
            new JsonMember("eventParams", new JsonObject(parameters)),
            Text("eventTimestamp", MomentOf(at)),
            Text("eventUUID", id),
            Text("userID", player.Text),
        };

        /// <summary>What each of Unity's own events says: the game's build, and what sent it.</summary>
        private static IEnumerable<JsonMember> UnitysOwn(string build) => new[] { Text("clientVersion", build), Text("sdkMethod", Sender) };

        /// <summary>The members as parameters, all on one level: "plan_grade": {"par": 14} becomes "plan_par": 14.</summary>
        private static IEnumerable<JsonMember> ParametersOf(IEnumerable<JsonMember> members) => members.SelectMany(member =>
            member.Value is JsonObject grade
                ? grade.Members.Select(part => new JsonMember(member.Name.Replace("grade", part.Name, StringComparison.Ordinal), part.Value))
                : new[] { new JsonMember(ParameterNameOf(member.Name), member.Value) });

        /// <summary>The parameter's name: the member's own, unless Unity keeps that for itself.</summary>
        private static string ParameterNameOf(string member) => member switch
        {
            "mode" => "play_mode",
            "set" => "level_set",
            "source" => "gold_source",
            "grant" => "ad_grant",
            _ => member,
        };

        /// <summary>An id in the form of a UUID, always the same for the same values: half of their SHA-256.</summary>
        private static string IdOf(params JsonValue[] values)
        {
            string digits = JsonWriter.Fingerprint(new JsonArray(values));
            return string.Join("-", digits.Substring(0, 8), digits.Substring(8, 4), digits.Substring(12, 4), digits.Substring(16, 4), digits.Substring(20, 12));
        }

        /// <summary>A moment as they read it: "2026-12-25 01:20:33.000", in UTC.</summary>
        private static string MomentOf(UtcInstant at)
        {
            var second = (int)(at.UnixSeconds % SecondsPerDay);
            string time = string.Join(":", TwoDigits(second / SecondsPerHour), TwoDigits(second / SecondsPerMinute % 60), TwoDigits(second % SecondsPerMinute));
            return string.Concat(DailyLevel.KeyOf(at.Day), " ", time, ".000");
        }

        private static string TwoDigits(int value) => value.ToString("D2", CultureInfo.InvariantCulture);

        private static JsonMember Text(string name, string value) => new JsonMember(name, new JsonString(value));
    }
}
