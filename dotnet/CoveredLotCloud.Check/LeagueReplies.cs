using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// GetLeague's answers as the phone reads them: each whole Cloud Code reply goes through Core's own reader
    /// (<see cref="LeagueAnswerJson"/>), so a reply the phone could not read passes no check. The reader already refuses a
    /// table whose rows are not from the most points down, hold a place other than the one their points give (Q187), or
    /// hold not exactly one row of the player's own; the checks here add what only the check knows (docs/league-server.md
    /// section 8): which period the table must show, how many of its days are left, today's included, and the points the
    /// player's own row must hold. Each check gives what it found wrong, and nothing when the table holds.
    /// </summary>
    public static class LeagueReplies
    {
        /// <summary>GetLeague's answer of 200; none for any other answer.</summary>
        public static Option<LeagueAnswer> AnswerIn(Reply reply) =>
            reply.Status == HttpStatusCode.OK && LeagueAnswerJson.ReadLeague(reply.Text) is FileLoadResult<LeagueAnswer>.Loaded { Value: LeagueAnswer answer }
                ? Option.Some(answer)
                : Option.None<LeagueAnswer>();

        /// <summary>Whether neither table of the answer has started, the month's there only when asked for, and no result is shown.</summary>
        public static bool IsNotStarted(LeagueAnswer answer, bool withMonth) =>
            answer.Week is LeagueTable.NotStarted
            && (withMonth ? answer.Month.TryGet(out LeagueTable? month) && month is LeagueTable.NotStarted : !answer.Month.HasValue)
            && answer.Results.Count == 0;

        /// <summary>What is wrong with the table as the player's standings in the period on the day, their row at the points.</summary>
        public static IReadOnlyList<string> ProblemsOf(LeagueTable table, LeaguePeriod period, DailyDay today, LeaguePoints points)
        {
            if (table is not LeagueTable.Standings standings)
            {
                return new[] { "the table has not started" };
            }

            var problems = new List<string>();
            if (standings.Period != period.Key)
            {
                problems.Add("its period is " + standings.Period + ", not " + period.Key);
            }

            int daysLeft = today.DaysUntil(period.Next);
            if (standings.DaysLeft != daysLeft)
            {
                problems.Add(Number(standings.DaysLeft) + " days are left in it, not " + Number(daysLeft));
            }

            if (OwnRowIn(table).TryGet(out LeagueRow? own) && own.Points != points)
            {
                problems.Add("the player's row has " + own.Points + " points, not " + points);
            }

            return problems;
        }

        /// <summary>The table's rows; none when it has not started.</summary>
        public static IReadOnlyList<LeagueRow> RowsOf(LeagueTable table) =>
            table is LeagueTable.Standings standings ? standings.Rows : Array.Empty<LeagueRow>();

        /// <summary>The player's own row in the table; none when it has not started.</summary>
        public static Option<LeagueRow> OwnRowIn(LeagueTable table) =>
            RowsOf(table).FirstOrDefault(row => row.IsYou) is LeagueRow own ? Option.Some(own) : Option.None<LeagueRow>();

        /// <summary>Whether a row of the table has the name, whatever sign stands beside it.</summary>
        public static bool HoldsName(LeagueTable table, LeagueName name) => RowsOf(table).Any(row => row.Badge.Name == name);

        /// <summary>Whether a row of the table has the badge: the name with that sign beside it, or with none.</summary>
        public static bool HoldsBadge(LeagueTable table, PlayerBadge badge) => RowsOf(table).Any(row => row.Badge == badge);

        /// <summary>
        /// Whether two members' tables show the same rows: the same badges, tags, points and places, in the same order. Each
        /// marks its own member's row, so that mark is left out.
        /// </summary>
        public static bool SameRows(LeagueTable left, LeagueTable right)
        {
            IReadOnlyList<LeagueRow> leftRows = RowsOf(left);
            IReadOnlyList<LeagueRow> rightRows = RowsOf(right);
            return leftRows.Count == rightRows.Count
                && leftRows.Zip(rightRows).All(pair => SameRow(pair.First, pair.Second));
        }

        /// <summary>The table in words, for a failure's line: "not started", or its period, its days left and its rows.</summary>
        public static string Describe(LeagueTable table) => table switch
        {
            LeagueTable.Standings standings => standings.Period + ", " + Number(standings.DaysLeft) + " days left: "
                + string.Join(", ", standings.Rows.Select(row => "[" + row.Badge + "] " + row.Points + " at " + row.Place + (row.IsYou ? " (you)" : ""))),
            _ => "not started",
        };

        private static bool SameRow(LeagueRow left, LeagueRow right) =>
            left.Badge == right.Badge && left.Tag == right.Tag && left.Points == right.Points && left.Place == right.Place;

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
