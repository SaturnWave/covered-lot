using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The stored values of the league (docs/league-server.md) and the duels (docs/duel-server.md) in JSON, each an
    /// object with a version field "v" 1 among its names, the league's as <see cref="LeagueAnswerJson"/> spells them.
    /// Only the module and its tools write them, so the readers here throw <see cref="FormatException"/>, with the text
    /// given, for any other shape.
    /// </summary>
    internal static class StoredJson
    {
        public const string VersionField = "v";

        public const int Version = 1;

        /// <summary>The value as an object of exactly the count of fields, version 1 among them.</summary>
        public static JObject ObjectOf(JToken value, int fieldCount, string what) =>
            value is JObject fields && fields.Count == fieldCount && CountIn(fields, VersionField, Version, what) == Version
                ? fields
                : throw new FormatException(what + " is not an object of v 1 and its fields.");

        /// <summary>The field as a whole number from 0 to the most.</summary>
        public static int CountIn(JObject owner, string field, int most, string what) =>
            owner[field] is JValue { Type: JTokenType.Integer, Value: long count } && count >= 0 && count <= most
                ? (int)count
                : throw new FormatException(what + " has no " + field + " from 0 to its most.");

        public static string TextIn(JObject owner, string field, string what) =>
            owner[field] is JValue { Type: JTokenType.String, Value: string text }
                ? text
                : throw new FormatException(what + " has no " + field + " text.");

        public static bool FlagIn(JObject owner, string field, string what) =>
            owner[field] is JValue { Type: JTokenType.Boolean, Value: bool flag }
                ? flag
                : throw new FormatException(what + " has no " + field + " flag.");

        /// <summary>The field as a closed set's value, an enum's, through its spelling on the wire.</summary>
        public static T NamedIn<T>(JObject owner, string field, Func<string, Option<T>> named, string what)
            where T : struct =>
            named(TextIn(owner, field, what)).TryGet(out T value)
                ? value
                : throw new FormatException(what + " has a " + field + " that names nothing.");

        /// <summary>
        /// A name as stored: its two numbers, <c>[first, second]</c>, each a long, as Newtonsoft keeps a whole number read from
        /// text, so that a value reads the same before its trip through Cloud Save as after it.
        /// </summary>
        public static JArray ArrayOf(LeagueName name) => new(new JValue((long)name.First), new JValue((long)name.Second));

        public static LeagueName NameIn(JObject owner, string what)
        {
            if (!(owner[LeagueAnswerJson.NameMember] is JArray { Count: 2 } numbers)
                || !(numbers[0] is JValue { Type: JTokenType.Integer, Value: long first })
                || !(numbers[1] is JValue { Type: JTokenType.Integer, Value: long second })
                || first < 0 || first >= LeagueName.NumberCount || second < 0 || second >= LeagueName.NumberCount)
            {
                throw new FormatException(what + " has no name of two numbers below 65,536.");
            }

            return new LeagueName((int)first, (int)second);
        }
    }
}
