using System;
using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// The player's league as the phone keeps it (<see cref="LeagueBook"/>), in canonical JSON:
    /// <code>
    /// {
    ///   "format": "covered-lot-league", "formatVersion": 1, "membership": "in",
    ///   "week": { "period": "2026-12-14", "days-left": 4, "rows": [ … ] },
    ///   "month": { "period": "2026-12", "days-left": 15, "rows": [ … ] },
    ///   "results": [ { "kind": "weekly", "period": "2026-12-07", "place": 14, "size": 30, "points": 12, "band": "eleventh-to-twentieth" } ],
    ///   "signToSend": "snail"
    /// }
    /// </code>
    /// The tables' rows and the results are spelt as the server's answers spell them (<see cref="LeagueAnswerJson"/>). There is
    /// a "week" and a "month" once the server gave one, and a "signToSend" while a sign waits for the server, "none" when the
    /// player wants no sign. A player who is not in the league has none of the three, and no results. Reading is strict: a
    /// text that holds anything else is no book.
    /// </summary>
    public static class LeagueBookJson
    {
        public const string Format = "covered-lot-league";
        public const int FormatVersion = 1;

        private const string FormatMember = "format";
        private const string FormatVersionMember = "formatVersion";
        private const string MembershipMember = "membership";
        private const string SignToSendMember = "signToSend";

        private static readonly ReadOnlyArray<LeagueMembership> Memberships = ReadOnlyArray.Of(
            LeagueMembership.NotAsked, LeagueMembership.In, LeagueMembership.Leaving, LeagueMembership.Out);

        public static string Write(LeagueBook book)
        {
            var members = new List<JsonMember>
            {
                new(FormatMember, new JsonString(Format)),
                new(FormatVersionMember, new JsonInteger(FormatVersion)),
                new(MembershipMember, new JsonString(NameOf(book.Membership))),
                new(LeagueAnswerJson.ResultsMember, ArrayOf(book.Results, JsonOf)),
            };
            if (book.Week.TryGet(out LeagueTable.Standings? week))
            {
                members.Add(new JsonMember(LeagueAnswerJson.WeekMember, JsonOf(week)));
            }

            if (book.Month.TryGet(out LeagueTable.Standings? month))
            {
                members.Add(new JsonMember(LeagueAnswerJson.MonthMember, JsonOf(month)));
            }

            if (book.SignToSend.TryGet(out SignToSend? waiting))
            {
                members.Add(new JsonMember(SignToSendMember, new JsonString(LeagueAnswerJson.ChoiceOf(waiting.Sign))));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<LeagueBook> Read(string text)
        {
            var problems = new List<FileProblem>();
            if (!(JsonReader.Parse(text) is JsonParseResult.Parsed parsed))
            {
                problems.Add(new FileProblem("$", "is not JSON"));
                return new FileLoadResult<LeagueBook>.Invalid(problems);
            }

            JsonFields? root = JsonFields.Of(parsed.Value, "$", problems);
            LeagueBook? book = root == null ? null : BookOf(root, problems);
            return book != null && problems.Count == 0
                ? new FileLoadResult<LeagueBook>.Loaded(book)
                : new FileLoadResult<LeagueBook>.Invalid(problems);
        }

        private static string NameOf(LeagueMembership membership) => membership switch
        {
            LeagueMembership.NotAsked => "not-asked",
            LeagueMembership.In => "in",
            LeagueMembership.Leaving => "leaving",
            LeagueMembership.Out => "out",
            _ => throw new ArgumentOutOfRangeException(nameof(membership), membership, "The book has no name for this membership."),
        };

        private static JsonArray ArrayOf<T>(ReadOnlyArray<T> items, Func<T, JsonObject> jsonOf)
        {
            var values = new List<JsonValue>(items.Count);
            foreach (T item in items)
            {
                values.Add(jsonOf(item));
            }

            return new JsonArray(values);
        }

        private static JsonObject JsonOf(LeagueTable.Standings table) => new(new[]
        {
            new JsonMember(LeagueAnswerJson.PeriodMember, new JsonString(table.Period)),
            new JsonMember(LeagueAnswerJson.DaysLeftMember, new JsonInteger(table.DaysLeft)),
            new JsonMember(LeagueAnswerJson.RowsMember, ArrayOf(table.Rows, JsonOf)),
        });

        private static JsonObject JsonOf(LeagueRow row)
        {
            LeagueName name = row.Badge.Name;
            var members = new List<JsonMember>
            {
                new(LeagueAnswerJson.NameMember, new JsonArray(new JsonValue[] { new JsonInteger(name.First), new JsonInteger(name.Second) })),
                new(LeagueAnswerJson.PointsMember, new JsonInteger(row.Points.Value)),
                new(LeagueAnswerJson.PlaceMember, new JsonInteger(row.Place.Value)),
            };
            if (row.Badge.Sign.TryGet(out PlayerSign sign))
            {
                members.Add(new JsonMember(LeagueAnswerJson.SignMember, new JsonString(LeagueAnswerJson.NameOf(sign))));
            }

            if (row.Tag.TryGet(out LeagueBand tag))
            {
                members.Add(new JsonMember(LeagueAnswerJson.TagMember, new JsonString(LeagueAnswerJson.NameOf(tag))));
            }

            if (row.IsYou)
            {
                members.Add(new JsonMember(LeagueAnswerJson.YouMember, JsonBoolean.True));
            }

            return new JsonObject(members);
        }

        private static JsonObject JsonOf(LeagueResult result) => new(new[]
        {
            new JsonMember(LeagueAnswerJson.KindMember, new JsonString(LeagueAnswerJson.NameOf(result.Kind))),
            new JsonMember(LeagueAnswerJson.PeriodMember, new JsonString(result.Period)),
            new JsonMember(LeagueAnswerJson.PlaceMember, new JsonInteger(result.Place.Value)),
            new JsonMember(LeagueAnswerJson.SizeMember, new JsonInteger(result.Size)),
            new JsonMember(LeagueAnswerJson.PointsMember, new JsonInteger(result.Points.Value)),
            new JsonMember(LeagueAnswerJson.BandMember, new JsonString(LeagueAnswerJson.NameOf(result.Band))),
        });

        private static LeagueBook? BookOf(JsonFields root, List<FileProblem> problems)
        {
            string? format = root.RequiredString(FormatMember);
            if (format != null && format != Format)
            {
                root.Report(FormatMember, "is not " + Format);
            }

            long? version = root.RequiredInteger(FormatVersionMember, FormatVersion, FormatVersion);
            Option<LeagueMembership> membership = AnswerFields.NamedIn(root, MembershipMember, MembershipNamed, "is no membership of the league");
            Option<LeagueTable.Standings> week = TableIn(root, LeagueAnswerJson.WeekMember, LeagueKind.Weekly, problems);
            Option<LeagueTable.Standings> month = TableIn(root, LeagueAnswerJson.MonthMember, LeagueKind.Monthly, problems);
            List<LeagueResult>? results = ResultsIn(root, problems);
            Option<SignToSend> sign = SignIn(root);
            root.RejectUnknownFields();
            if (format != Format || version == null || !membership.TryGet(out LeagueMembership kept) || results == null)
            {
                return null;
            }

            if (kept != LeagueMembership.In && (week.HasValue || month.HasValue || results.Count > 0 || sign.HasValue))
            {
                root.Report(MembershipMember, "is not of a player who is in the league, and the book holds something of theirs");
                return null;
            }

            return new LeagueBook(kept, week, month, ReadOnlyArray.CopyOf(results), sign);
        }

        private static Option<LeagueMembership> MembershipNamed(string name) => WireNames.Named(Memberships, NameOf, name);

        /// <summary>The table the member holds; None when the book has none, and after reporting why it does not read.</summary>
        private static Option<LeagueTable.Standings> TableIn(JsonFields root, string member, LeagueKind kind, List<FileProblem> problems)
        {
            JsonValue? value = root.Optional(member);
            JsonFields? fields = value == null ? null : JsonFields.Of(value, root.PathOf(member), problems);
            if (fields == null)
            {
                return Option.None<LeagueTable.Standings>();
            }

            LeagueTable.Standings? table = LeagueAnswerJson.StandingsOf(fields, kind, problems);
            fields.RejectUnknownFields();
            return table == null ? Option.None<LeagueTable.Standings>() : Option.Some(table);
        }

        /// <summary>The results, at most one of each kind of league and the week's first; null after reporting why not.</summary>
        private static List<LeagueResult>? ResultsIn(JsonFields root, List<FileProblem> problems)
        {
            List<LeagueResult>? results = LeagueAnswerJson.ResultsOf(root, problems);
            for (int index = 1; results != null && index < results.Count; index++)
            {
                if (results[index - 1].Kind >= results[index].Kind)
                {
                    root.Report(LeagueAnswerJson.ResultsMember, "are not one of each kind of league at most, the week's first");
                    return null;
                }
            }

            return results;
        }

        /// <summary>The sign that waits for the server; None when none does, and after reporting why it does not read.</summary>
        private static Option<SignToSend> SignIn(JsonFields root)
        {
            if (root.Optional(SignToSendMember) == null)
            {
                return Option.None<SignToSend>();
            }

            string? name = root.RequiredString(SignToSendMember);
            if (name == LeagueAnswerJson.NoSign)
            {
                return Option.Some(new SignToSend(Option.None<PlayerSign>()));
            }

            if (name != null && LeagueAnswerJson.SignNamed(name).TryGet(out PlayerSign sign))
            {
                return Option.Some(new SignToSend(Option.Some(sign)));
            }

            root.Report(SignToSendMember, "is neither a sign nor " + LeagueAnswerJson.NoSign);
            return Option.None<SignToSend>();
        }
    }
}
