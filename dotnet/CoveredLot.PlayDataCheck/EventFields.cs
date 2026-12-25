using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.PlayDataCheck
{
    /// <summary>
    /// One JSON object's fields as the schema test reads them (<see cref="EventSchema"/>): each read names a field as one
    /// the object may have and notes any problem with it as "path.field: what is wrong"; <see cref="NoOthers"/> then refuses
    /// every field no read named. A read that finds a problem gives None, so a rule that depends on the field is skipped
    /// rather than reported twice.
    /// </summary>
    internal sealed partial class EventFields
    {
        private readonly JsonObject _object;
        private readonly string _path;
        private readonly List<string> _problems;
        private readonly HashSet<string> _named = new(StringComparer.Ordinal);

        public EventFields(JsonObject json, string path, List<string> problems)
        {
            _object = json;
            _path = path;
            _problems = problems;
        }

        /// <summary>Whether the field is there, without naming it.</summary>
        public bool Has(string name) => _object.Find(name) is not null;

        /// <summary>Names a field whose rule depends on another field that has a problem, so it is not refused as unknown.</summary>
        public void Skip(string name) => _named.Add(name);

        /// <summary>A field that must hold one of the words.</summary>
        public Option<string> Word(string name, IEnumerable<string> words)
        {
            if (!Required(name).TryGet(out JsonValue? value))
            {
                return Option.None<string>();
            }

            if (value is JsonString text && words.Contains(text.Value))
            {
                return Option.Some(text.Value);
            }

            return Wrong<string>(name, value, "not one of " + string.Join(", ", words));
        }

        /// <summary>A field that must hold a string with at least one character.</summary>
        public Option<string> Text(string name)
        {
            if (!Required(name).TryGet(out JsonValue? value))
            {
                return Option.None<string>();
            }

            return value is JsonString { Value.Length: > 0 } text ? Option.Some(text.Value) : Wrong<string>(name, value, "not a string with text");
        }

        /// <summary>A field that must hold a whole number in decimal digits, as a string.</summary>
        public Option<string> Digits(string name) => Matching(name, DecimalDigits(), "not a string of decimal digits");

        /// <summary>A field that must hold an amount of money: a currency's code and minor units, as "USD 499".</summary>
        public Option<string> Money(string name) => Matching(name, CurrencyAndMinorUnits(), "not a currency's code and minor units (as USD 499)");

        /// <summary>A field that must hold the name of a type, as "NullReferenceException", of 64 characters at most, so no sentence.</summary>
        public Option<string> TypeName(string name) => Matching(name, NameOfAType(), "not the name of a type");

        /// <summary>A field that must hold a SHA-256 hash in lower-case hex digits.</summary>
        public Option<string> Hash(string name) => Matching(name, Sha256(), "not a hash of 64 lower-case hex digits");

        /// <summary>A field that must hold a real-money label: a currency's code and minor units, as "USD 50", or gold_not_sold.</summary>
        public Option<string> MoneyLabel(string name)
        {
            if (!Required(name).TryGet(out JsonValue? value))
            {
                return Option.None<string>();
            }

            return value is JsonString text && (text.Value == "gold_not_sold" || CurrencyAndMinorUnits().IsMatch(text.Value))
                ? Option.Some(text.Value)
                : Wrong<string>(name, value, "not a currency's code and minor units (as USD 50) or gold_not_sold");
        }

        /// <summary>A field that must hold a whole number of at least <paramref name="least"/>.</summary>
        public Option<long> Whole(string name, long least) => Whole(name, least, long.MaxValue, "at least " + Number(least));

        /// <summary>A field that must hold a whole number from <paramref name="least"/> to <paramref name="most"/>.</summary>
        public Option<long> Whole(string name, long least, long most) => Whole(name, least, most, Number(least) + " to " + Number(most));

        /// <summary>A field that must hold a whole number below zero.</summary>
        public Option<long> Negative(string name) => Whole(name, long.MinValue, -1, "below zero");

        /// <summary>A field that must hold true or false.</summary>
        public Option<bool> Flag(string name)
        {
            if (!Required(name).TryGet(out JsonValue? value))
            {
                return Option.None<bool>();
            }

            return value is JsonBoolean flag ? Option.Some(flag.Value) : Wrong<bool>(name, value, "not true or false");
        }

        /// <summary>A field that must hold an object, whose fields the caller reads in turn.</summary>
        public Option<EventFields> Object(string name)
        {
            if (!Required(name).TryGet(out JsonValue? value))
            {
                return Option.None<EventFields>();
            }

            return value is JsonObject json
                ? Option.Some(new EventFields(json, _path + "." + name, _problems))
                : Wrong<EventFields>(name, value, "not an object");
        }

        /// <summary>A field the event must not have here, for the reason given.</summary>
        public void Absent(string name, string rule)
        {
            _named.Add(name);
            if (Has(name))
            {
                Report(name, "present, but " + rule);
            }
        }

        public void Report(string name, string problem) => _problems.Add(_path + "." + name + ": " + problem);

        /// <summary>Refuses every field that no read named: §5 gives the event no such field.</summary>
        public void NoOthers()
        {
            foreach (JsonMember member in _object.Members.Where(member => !_named.Contains(member.Name)))
            {
                Report(member.Name, "not a field section 5 gives here");
            }
        }

        private Option<string> Matching(string name, Regex form, string expected)
        {
            if (!Required(name).TryGet(out JsonValue? value))
            {
                return Option.None<string>();
            }

            return value is JsonString text && form.IsMatch(text.Value) ? Option.Some(text.Value) : Wrong<string>(name, value, expected);
        }

        private Option<long> Whole(string name, long least, long most, string range)
        {
            if (!Required(name).TryGet(out JsonValue? value))
            {
                return Option.None<long>();
            }

            return value is JsonInteger whole && whole.Value >= least && whole.Value <= most
                ? Option.Some(whole.Value)
                : Wrong<long>(name, value, "not a whole number " + range);
        }

        private Option<JsonValue> Required(string name)
        {
            _named.Add(name);
            if (_object.Find(name) is JsonValue value)
            {
                return Option.Some(value);
            }

            Report(name, "missing");
            return Option.None<JsonValue>();
        }

        private Option<T> Wrong<T>(string name, JsonValue value, string expected)
        {
            Report(name, Shown(value) + ", " + expected);
            return Option.None<T>();
        }

        /// <summary>A value as the problem shows it: its canonical JSON, cut to 60 characters.</summary>
        private static string Shown(JsonValue value)
        {
            string json = JsonWriter.Canonical(value);
            return json.Length <= 60 ? json : string.Concat(json.AsSpan(0, 60), "...");
        }

        private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

        [GeneratedRegex("^[0-9]+$", RegexOptions.CultureInvariant)]
        private static partial Regex DecimalDigits();

        [GeneratedRegex("^[A-Z]{3} [0-9]+$", RegexOptions.CultureInvariant)]
        private static partial Regex CurrencyAndMinorUnits();

        [GeneratedRegex("^[A-Za-z0-9._+`]{1,64}$", RegexOptions.CultureInvariant)]
        private static partial Regex NameOfAType();

        [GeneratedRegex("^[0-9a-f]{64}$", RegexOptions.CultureInvariant)]
        private static partial Regex Sha256();
    }
}
