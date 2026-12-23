using System;
using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The league on the wire (docs/league-server.md), spelt here once for both ends: the module writes GetLeague's answer
    /// and its own stored values with these names, and the phone reads Cloud Code's reply with <see cref="ReadLeague"/>.
    /// GetLeague answers <c>{"week":{…},"results":[]}</c>, with the month's table under "month" when the call asked for it
    /// (Q189). A table is <c>{"state":"not-started"}</c> before the player's first counted daily of its period, or
    /// <c>{"state":"standings","period":"2026-12-14","days-left":3,"rows":[{"name":[12,345],"sign":"snail","tag":"third","points":12,"place":1,"you":true},…]}</c>,
    /// "sign" and "tag" only in the row of a member who has one.
    /// The results are the closed periods' that the player was not shown before, each
    /// <c>{"kind":"weekly","period":"2026-12-07","place":3,"size":30,"points":12,"band":"third"}</c>.
    /// </summary>
    public static class LeagueAnswerJson
    {
        public const string WeekMember = "week";

        /// <summary>The month's table: only in an answer to a call that asked for it.</summary>
        public const string MonthMember = "month";

        /// <summary>The results of closed periods that the player was not shown before, oldest first; an empty array when there is none.</summary>
        public const string ResultsMember = "results";

        /// <summary>A table's state: not started, or the standings of the player's group.</summary>
        public const string StateMember = "state";

        public const string NotStartedState = "not-started";

        public const string StandingsState = "standings";

        /// <summary>A period's key: a week's Monday, yyyy-MM-dd, or a month, yyyy-MM.</summary>
        public const string PeriodMember = "period";

        /// <summary>How many of the period's days are left, today's included.</summary>
        public const string DaysLeftMember = "days-left";

        /// <summary>The group's rows, from the most points down.</summary>
        public const string RowsMember = "rows";

        /// <summary>A player's name: its two numbers, <c>[first, second]</c> (<see cref="LeagueName"/>).</summary>
        public const string NameMember = "name";

        /// <summary>The sign beside a player's name (<see cref="NameOf(PlayerSign)"/>), there only when they stand one; and ChooseSign's parameter.</summary>
        public const string SignMember = "sign";

        /// <summary>The word for no sign, where a word must stand (<see cref="ChoiceOf"/>).</summary>
        public const string NoSign = "none";

        /// <summary>A row's tag: the band of the member's place in the period just before (<see cref="NameOf(LeagueBand)"/>), there only when they had one.</summary>
        public const string TagMember = "tag";

        public const string PointsMember = "points";

        public const string PlaceMember = "place";

        /// <summary>The player's own row holds this member, true; no other row holds it.</summary>
        public const string YouMember = "you";

        /// <summary>A result's kind of league (<see cref="NameOf(LeagueKind)"/>).</summary>
        public const string KindMember = "kind";

        /// <summary>How many players a closed group ranked.</summary>
        public const string SizeMember = "size";

        /// <summary>A result's band (<see cref="NameOf(LeagueBand)"/>).</summary>
        public const string BandMember = "band";

        private const int MonthKeyLength = 7;

        private const int DaysInWeek = 7;

        private const int MostDaysInMonth = 31;

        private static readonly ReadOnlyArray<LeagueKind> Kinds = ReadOnlyArray.CopyOf(new[] { LeagueKind.Weekly, LeagueKind.Monthly });

        private static readonly ReadOnlyArray<LeagueBand> Bands = ReadOnlyArray.CopyOf(new[]
        {
            LeagueBand.First, LeagueBand.Second, LeagueBand.Third, LeagueBand.FourthToTenth, LeagueBand.EleventhToTwentieth, LeagueBand.TwentyFirstOn,
        });

        private static readonly ReadOnlyArray<PlayerSign> Signs = ReadOnlyArray.CopyOf(new[]
        {
            PlayerSign.Thumb, PlayerSign.Wave, PlayerSign.Flag, PlayerSign.Cup, PlayerSign.Moon, PlayerSign.Hat, PlayerSign.Snail, PlayerSign.Heart,
        });

        /// <summary>The kind as the wire spells it.</summary>
        public static string NameOf(LeagueKind kind) => kind switch
        {
            LeagueKind.Weekly => "weekly",
            LeagueKind.Monthly => "monthly",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of league."),
        };

        /// <summary>The kind the wire spells so; None for any other text.</summary>
        public static Option<LeagueKind> KindNamed(string name) => WireNames.Named(Kinds, NameOf, name);

        /// <summary>The band as the wire spells it.</summary>
        public static string NameOf(LeagueBand band) => band switch
        {
            LeagueBand.First => "first",
            LeagueBand.Second => "second",
            LeagueBand.Third => "third",
            LeagueBand.FourthToTenth => "fourth-to-tenth",
            LeagueBand.EleventhToTwentieth => "eleventh-to-twentieth",
            LeagueBand.TwentyFirstOn => "twenty-first-on",
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Not a band of the league."),
        };

        /// <summary>The band the wire spells so; None for any other text.</summary>
        public static Option<LeagueBand> BandNamed(string name) => WireNames.Named(Bands, NameOf, name);

        /// <summary>The sign as the wire spells it.</summary>
        public static string NameOf(PlayerSign sign) => sign switch
        {
            PlayerSign.Thumb => "thumb",
            PlayerSign.Wave => "wave",
            PlayerSign.Flag => "flag",
            PlayerSign.Cup => "cup",
            PlayerSign.Moon => "moon",
            PlayerSign.Hat => "hat",
            PlayerSign.Snail => "snail",
            PlayerSign.Heart => "heart",
            _ => throw new ArgumentOutOfRangeException(nameof(sign), sign, "Not a sign."),
        };

        /// <summary>
        /// The sign's name, or <see cref="NoSign"/> for none: for ChooseSign's parameter and the key of the module's rating
        /// board, which always hold a word.
        /// </summary>
        public static string ChoiceOf(Option<PlayerSign> sign) => sign.TryGet(out PlayerSign chosen) ? NameOf(chosen) : NoSign;

        /// <summary>The sign the wire spells so; None for any other text, <see cref="NoSign"/> among them.</summary>
        public static Option<PlayerSign> SignNamed(string name) => WireNames.Named(Signs, NameOf, name);

        /// <summary>Whether the text is a period's key of the kind: a day's key, yyyy-MM-dd, for a week, and yyyy-MM, of a real month, for a month.</summary>
        public static bool IsPeriodKey(LeagueKind kind, string text) => kind switch
        {
            LeagueKind.Weekly => DailyLevel.IsDayKey(text),
            LeagueKind.Monthly => text.Length == MonthKeyLength && DailyLevel.IsDayKey(text + "-01"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of league."),
        };

        /// <summary>
        /// GetLeague's answer in Cloud Code's reply, or every problem found, each with its path. The answer, the module's
        /// own, is read strictly: each table in a state, with only that state's members; a table's rows from the most
        /// points down, each place the one its points give (Q187), and exactly one row the player's; points within what
        /// a period can score; and each result's period a key of its kind, its size at least its place.
        /// </summary>
        public static FileLoadResult<LeagueAnswer> ReadLeague(string reply) => ModuleReply.Read(reply, LeagueOf);

        private static LeagueAnswer? LeagueOf(JsonFields answer, List<FileProblem> problems)
        {
            LeagueTable? week = answer.RequiredObject(WeekMember) is JsonFields weekTable ? TableOf(weekTable, LeagueKind.Weekly, problems) : null;
            bool hasMonth = answer.Optional(MonthMember) != null;
            LeagueTable? month = hasMonth && answer.RequiredObject(MonthMember) is JsonFields monthTable
                ? TableOf(monthTable, LeagueKind.Monthly, problems)
                : null;
            List<LeagueResult>? results = ResultsOf(answer, problems);
            answer.RejectUnknownFields();
            if (week == null || results == null)
            {
                return null;
            }

            if (!hasMonth)
            {
                return new LeagueAnswer(week, Option.None<LeagueTable>(), ReadOnlyArray.CopyOf(results));
            }

            return month == null ? null : new LeagueAnswer(week, Option.Some(month), ReadOnlyArray.CopyOf(results));
        }

        private static LeagueTable? TableOf(JsonFields table, LeagueKind kind, List<FileProblem> problems)
        {
            LeagueTable? read;
            switch (table.RequiredString(StateMember))
            {
                case NotStartedState:
                    read = new LeagueTable.NotStarted();
                    break;
                case StandingsState:
                    read = StandingsOf(table, kind, problems);
                    break;
                case null:
                    return null;
                default:
                    table.Report(StateMember, "is neither " + NotStartedState + " nor " + StandingsState);
                    return null;
            }

            table.RejectUnknownFields();
            return read;
        }

        /// <summary>The standings a table of the kind holds, its state and its other members aside; null after reporting why not.</summary>
        internal static LeagueTable.Standings? StandingsOf(JsonFields table, LeagueKind kind, List<FileProblem> problems)
        {
            string? period = PeriodOf(table, kind);
            long? daysLeft = table.RequiredInteger(DaysLeftMember, 1, kind == LeagueKind.Weekly ? DaysInWeek : MostDaysInMonth);
            List<LeagueRow>? rows = RowsOf(table, kind, problems);
            return period == null || daysLeft == null || rows == null
                ? null
                : new LeagueTable.Standings(period, (int)daysLeft.Value, ReadOnlyArray.CopyOf(rows));
        }

        /// <summary>The table's rows, after the checks across them: from the most points down, each at its points' place, one the player's own.</summary>
        private static List<LeagueRow>? RowsOf(JsonFields table, LeagueKind kind, List<FileProblem> problems)
        {
            if (!(AnswerFields.ObjectsOf(table, RowsMember, problems, fields => RowOf(fields, kind)) is List<LeagueRow> rows))
            {
                return null;
            }

            bool fromMostDown = rows.Zip(rows.Skip(1), (above, below) => above.Points.Value >= below.Points.Value).All(inOrder => inOrder);
            if (!fromMostDown)
            {
                table.Report(RowsMember, "are not from the most points down");
                return null;
            }

            IReadOnlyList<LeaguePlace> places = LeagueRules.PlacesOf(rows.Select(row => row.Points).ToList());
            if (!rows.Select(row => row.Place).SequenceEqual(places))
            {
                table.Report(RowsMember, "hold a place that is not the one their points give");
                return null;
            }

            if (rows.Count(row => row.IsYou) != 1)
            {
                table.Report(RowsMember, "hold not exactly one row of the player's own");
                return null;
            }

            return rows;
        }

        private static LeagueRow? RowOf(JsonFields row, LeagueKind kind)
        {
            Option<PlayerBadge> badge = AnswerFields.BadgeIn(row, NameMember, SignMember);
            bool tagRead = AnswerFields.OptionalNamedIn(row, TagMember, BandNamed, "names no band of the league", out Option<LeagueBand> tag);
            long? points = row.RequiredInteger(PointsMember, 0, LeagueRules.MostPoints(kind).Value);
            long? place = row.RequiredInteger(PlaceMember, 1, int.MaxValue);
            bool? isYou = AnswerFields.MarkIn(row, YouMember, "is not true, which only the player's own row holds");
            row.RejectUnknownFields();
            return badge.TryGet(out PlayerBadge shown) && tagRead && points != null && place != null && isYou != null
                ? new LeagueRow(shown, tag, new LeaguePoints((int)points.Value), new LeaguePlace((int)place.Value), isYou.Value)
                : null;
        }

        /// <summary>The results under <see cref="ResultsMember"/>, in their order; null after reporting why not.</summary>
        internal static List<LeagueResult>? ResultsOf(JsonFields answer, List<FileProblem> problems) =>
            AnswerFields.ObjectsOf(answer, ResultsMember, problems, ResultOf);

        private static LeagueResult? ResultOf(JsonFields result)
        {
            Option<LeagueKind> kind = AnswerFields.NamedIn(result, KindMember, KindNamed, "names no kind of league");
            string? period = result.RequiredString(PeriodMember);
            long? place = result.RequiredInteger(PlaceMember, 1, int.MaxValue);
            long? size = result.RequiredInteger(SizeMember, 1, int.MaxValue);
            long? points = result.RequiredInteger(PointsMember, 0, int.MaxValue);
            Option<LeagueBand> band = AnswerFields.NamedIn(result, BandMember, BandNamed, "names no band of the league");
            result.RejectUnknownFields();
            if (!kind.TryGet(out LeagueKind kindRead) || period == null || place == null || size == null || points == null || !band.TryGet(out LeagueBand bandRead))
            {
                return null;
            }

            if (!IsPeriodKey(kindRead, period))
            {
                result.Report(PeriodMember, "is not a key of a " + NameOf(kindRead) + " period");
                return null;
            }

            if (points.Value > LeagueRules.MostPoints(kindRead).Value)
            {
                result.Report(PointsMember, "is more than a " + NameOf(kindRead) + " period scores");
                return null;
            }

            if (size.Value < place.Value)
            {
                result.Report(SizeMember, "is below the place");
                return null;
            }

            return new LeagueResult(kindRead, period, new LeaguePlace((int)place.Value), (int)size.Value, new LeaguePoints((int)points.Value), bandRead);
        }

        /// <summary>The period's key of the kind that the table holds; null after reporting why not.</summary>
        private static string? PeriodOf(JsonFields table, LeagueKind kind)
        {
            string? period = table.RequiredString(PeriodMember);
            if (period != null && !IsPeriodKey(kind, period))
            {
                table.Report(PeriodMember, "is not a key of a " + NameOf(kind) + " period");
                return null;
            }

            return period;
        }
    }
}
