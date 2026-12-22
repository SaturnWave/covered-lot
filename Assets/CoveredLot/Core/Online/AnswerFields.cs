using System;
using System.Collections.Generic;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// What the readers of the module's answers read alike (<see cref="LeagueAnswerJson"/>, <see cref="DuelAnswerJson"/>,
    /// <see cref="RatingBoardJson"/>): a player's badge, a member that names a value of a closed set, a flag, a mark, and an
    /// array of objects. Each reports every problem it finds, with its path, as the readers do.
    /// </summary>
    internal static class AnswerFields
    {
        /// <summary>The badge the two members hold, the name and, where the player stands one, the sign; None after reporting why not.</summary>
        internal static Option<PlayerBadge> BadgeIn(JsonFields fields, string nameMember, string signMember)
        {
            Option<LeagueName> name = NameIn(fields, nameMember);
            bool signRead = OptionalNamedIn(fields, signMember, LeagueAnswerJson.SignNamed, "names no sign", out Option<PlayerSign> sign);
            return name.TryGet(out LeagueName named) && signRead ? Option.Some(new PlayerBadge(named, sign)) : Option.None<PlayerBadge>();
        }

        /// <summary>The name the member holds, two numbers each below <see cref="LeagueName.NumberCount"/>; None after reporting why not.</summary>
        private static Option<LeagueName> NameIn(JsonFields fields, string member)
        {
            if (!(fields.RequiredArray(member) is JsonArray numbers))
            {
                return Option.None<LeagueName>();
            }

            if (numbers.Items.Count != 2)
            {
                fields.Report(member, "does not hold two numbers");
                return Option.None<LeagueName>();
            }

            string path = fields.PathOf(member);
            long? first = fields.AsInteger(numbers.Items[0], JsonPath.Index(path, 0), 0, LeagueName.NumberCount - 1);
            long? second = fields.AsInteger(numbers.Items[1], JsonPath.Index(path, 1), 0, LeagueName.NumberCount - 1);
            return first != null && second != null
                ? Option.Some(new LeagueName((int)first.Value, (int)second.Value))
                : Option.None<LeagueName>();
        }

        /// <summary>The closed set's value that the member names; None after reporting a missing member or a name of no value.</summary>
        internal static Option<T> NamedIn<T>(JsonFields fields, string member, Func<string, Option<T>> named, string problem)
        {
            string? name = fields.RequiredString(member);
            if (name == null)
            {
                return Option.None<T>();
            }

            Option<T> value = named(name);
            if (!value.HasValue)
            {
                fields.Report(member, problem);
            }

            return value;
        }

        /// <summary>Whether the optional member reads: absent, as None, or the name of a value of the closed set; false after reporting why not.</summary>
        internal static bool OptionalNamedIn<T>(JsonFields fields, string member, Func<string, Option<T>> named, string problem, out Option<T> value)
        {
            if (fields.Optional(member) == null)
            {
                value = Option.None<T>();
                return true;
            }

            value = NamedIn(fields, member, named, problem);
            return value.HasValue;
        }

        /// <summary>The member's true or false; null after reporting a missing member or another value.</summary>
        internal static bool? BooleanIn(JsonFields fields, string member)
        {
            JsonValue? value = fields.Required(member);
            if (value == null)
            {
                return null;
            }

            if (value is JsonBoolean boolean)
            {
                return boolean.Value;
            }

            fields.Report(member, "is not true or false");
            return null;
        }

        /// <summary>Whether the object holds the mark, a member that is true where it is there; null after reporting another value as the problem.</summary>
        internal static bool? MarkIn(JsonFields fields, string member, string problem)
        {
            JsonValue? mark = fields.Optional(member);
            if (mark == null)
            {
                return false;
            }

            if (mark is JsonBoolean { Value: true })
            {
                return true;
            }

            fields.Report(member, problem);
            return null;
        }

        /// <summary>
        /// The values that <paramref name="read"/> reads from each object of the member's array, in its order; null when the
        /// member is no array, or after any item's problems are reported, each with its path.
        /// </summary>
        internal static List<T>? ObjectsOf<T>(JsonFields fields, string member, List<FileProblem> problems, Func<JsonFields, T?> read)
            where T : class
        {
            if (!(fields.RequiredArray(member) is JsonArray items))
            {
                return null;
            }

            var values = new List<T>(items.Items.Count);
            bool allRead = true;
            for (int index = 0; index < items.Items.Count; index++)
            {
                JsonFields? item = JsonFields.Of(items.Items[index], JsonPath.Index(fields.PathOf(member), index), problems);
                if (item != null && read(item) is T value)
                {
                    values.Add(value);
                }
                else
                {
                    allRead = false;
                }
            }

            return allRead ? values : null;
        }
    }
}
