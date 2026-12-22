using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The bots' run's league part (docs/league-server.md section 8), once every bot has played today's board. Each bot's
    /// first GetLeague joins it to this week's and this month's league: the first bot's alone, then the others' at once, as
    /// a rush of players after the daily would send them. A bot whose attempt was counted must be answered its own row at
    /// the points its result gives, in both tables, and its record must list both groups under its row's name; a bot whose
    /// attempt was not counted must be answered that neither table has started. Once every bot has joined, each counted bot
    /// reads its standings again: the bots of one group must be shown the same rows, each bot's row once; a group must
    /// hold no more than its size and as many more as a rush can add, one less than the join count's parts (section 1);
    /// and the groups the bots joined must follow each other. The run shows
    /// how long GetLeague took, and gives each counted bot's result as its week's standings show it at the end, which the
    /// week's close must give it when the bots are kept for it.
    /// </summary>
    public sealed class LeagueBots
    {
        private const string DayTurned = "The UTC day turned during the bots' league; run again.";

        private static readonly LeagueKind[] Kinds = { LeagueKind.Weekly, LeagueKind.Monthly };

        private readonly UgsRest _ugs;
        private readonly CheckReport _report;
        private readonly TimedCalls _joining = new(ModuleCall.GetLeagueFunction + " joining");
        private readonly TimedCalls _joined = new(ModuleCall.GetLeagueFunction + " once joined");

        public LeagueBots(UgsRest ugs, CheckReport report)
        {
            _ugs = ugs;
            _report = report;
        }

        /// <summary>
        /// The bots' league, in the order the bots were made: each counted bot kept with the week's result its standings give
        /// it at the end. Breaks off when the UTC day turned during it, as every expectation is of one day's periods.
        /// </summary>
        public async Task<KeptPlayers> RunAsync(IReadOnlyList<PlayedBot> bots)
        {
            DailyDay today = DailyDay.Today(TimeProvider.System);
            LeaguePeriod week = LeaguePeriod.Of(LeagueKind.Weekly, today);

            Reply firstJoin = await GetLeagueAsync(bots[0].Bot, _joining);
            Reply[] otherJoins = await Task.WhenAll(bots.Skip(1).Select(bot => GetLeagueAsync(bot.Bot, _joining)));
            Reply[] joins = otherJoins.Prepend(firstJoin).ToArray();
            for (int index = 0; index < bots.Count; index++)
            {
                ExpectJoined(bots[index], joins[index], today);
            }

            List<PlayedBot> counted = bots.Where(bot => bot.Counted.HasValue).ToList();
            RecordRead[] records = await Task.WhenAll(counted.Select(bot => RecordOfAsync(bot.Bot)));
            Reply[] standings = await Task.WhenAll(counted.Select(bot => GetLeagueAsync(bot.Bot, _joined)));
            var members = new List<Member>();
            for (int index = 0; index < counted.Count; index++)
            {
                if (MemberOf(counted[index], records[index], standings[index], today).TryGet(out Member? member))
                {
                    members.Add(member);
                }
            }

            foreach (LeagueKind kind in Kinds)
            {
                ExpectGroups(kind, members);
            }

            Console.WriteLine(_joining);
            Console.WriteLine(_joined);
            if (DailyDay.Today(TimeProvider.System) != today)
            {
                throw new CheckBrokeOffException(DayTurned);
            }

            return new KeptPlayers(week, members.Select(member => new KeptPlayer(member.Bot.Id, member.Bot.Session, ResultAtTheEnd(member.WeekTable))).ToList());
        }

        /// <summary>
        /// The week's result the standings show the player at the end of the run: its row's place and points, the rows as the
        /// group's size, and the place's band (Q186). The week's close must give it this result, while no player changes the
        /// group before it.
        /// </summary>
        public static LeagueResult ResultAtTheEnd(LeagueTable.Standings week) =>
            LeagueReplies.OwnRowIn(week).TryGet(out LeagueRow? own)
                ? new LeagueResult(LeagueKind.Weekly, week.Period, own.Place, week.Rows.Count, own.Points, LeagueRules.BandOf(own.Place))
                : throw new ArgumentException("The standings mark no row the player's.", nameof(week));

        /// <summary>
        /// The most players a group can hold after a rush: its size, and one more for each part of the join count but the one
        /// whose count the others read, as calls that read one sum and write different parts share an arrival number.
        /// </summary>
        public static int MostAfterARush(LeagueKind kind) => LeagueRules.GroupSize(kind) + PartNumber.Count - 1;

        /// <summary>The bot's first GetLeague: a counted bot joins both periods at its row's points; any other has not started.</summary>
        private void ExpectJoined(PlayedBot bot, Reply reply, DailyDay today)
        {
            if (!bot.Counted.TryGet(out DailyResult? result))
            {
                bool notStarted = LeagueReplies.AnswerIn(reply).TryGet(out LeagueAnswer? none) && LeagueReplies.IsNotStarted(none, withMonth: true);
                _report.Expect(notStarted, "GetLeague answers " + bot.Bot + ", whose attempt was not counted, that neither table has started", reply);
                return;
            }

            LeaguePoints points = LeaguePoints.Of(result);
            if (!LeagueReplies.AnswerIn(reply).TryGet(out LeagueAnswer? answer) || !answer.Month.TryGet(out LeagueTable? month))
            {
                _report.Expect(false, "GetLeague joins " + bot.Bot + " to this week's and this month's league", reply);
                return;
            }

            List<string> problems = LeagueReplies.ProblemsOf(answer.Week, LeaguePeriod.Of(LeagueKind.Weekly, today), today, points)
                .Concat(LeagueReplies.ProblemsOf(month, LeaguePeriod.Of(LeagueKind.Monthly, today), today, points)).ToList();
            _report.Expect(problems.Count == 0,
                "GetLeague joins " + bot.Bot + " to this week's and this month's league, its row at " + points + " points in both",
                string.Join("; ", problems) + " (" + LeagueReplies.Describe(answer.Week) + " | " + LeagueReplies.Describe(month) + ")");
        }

        /// <summary>
        /// The counted bot as its record and its second GetLeague show it once every bot has joined: its name, its groups and
        /// its standings in both. None, with the failure noted, when the record does not list both groups under its row's name.
        /// </summary>
        private Option<Member> MemberOf(PlayedBot bot, RecordRead record, Reply reply, DailyDay today)
        {
            string expectation = "the record " + LeagueRecord.Key + " of " + bot.Bot + " lists its groups of this week and this month, under its row's name";
            if (!LeagueReplies.AnswerIn(reply).TryGet(out LeagueAnswer? answer)
                || answer.Week is not LeagueTable.Standings week
                || !answer.Month.TryGet(out LeagueTable? monthTable) || monthTable is not LeagueTable.Standings month)
            {
                _report.Expect(false, "GetLeague answers " + bot.Bot + " its standings again once every bot has joined", reply);
                return Option.None<Member>();
            }

            if (record.Record.TryGet(out LeagueRecord? read)
                && read.Badge.TryGet(out PlayerBadge badge)
                && read.GroupIn(LeaguePeriod.Of(LeagueKind.Weekly, today)).TryGet(out LeagueGroup? weekGroup)
                && read.GroupIn(LeaguePeriod.Of(LeagueKind.Monthly, today)).TryGet(out LeagueGroup? monthGroup)
                && LeagueReplies.OwnRowIn(week).TryGet(out LeagueRow? row)
                && row.Badge == badge)
            {
                _report.Expect(true, expectation, "");
                return Option.Some(new Member(bot.Bot, badge, weekGroup, monthGroup, week, month));
            }

            _report.Expect(false, expectation, record.Seen);
            return Option.None<Member>();
        }

        /// <summary>
        /// The groups of the kind that the bots joined: in each, every bot shown the same rows, its own once, and no more
        /// players than a rush allows; and the groups' numbers following each other.
        /// </summary>
        private void ExpectGroups(LeagueKind kind, IReadOnlyList<Member> members)
        {
            var groups = members.GroupBy(member => member.GroupOf(kind).Number).OrderBy(group => group.Key).ToList();
            foreach (IGrouping<int, Member> group in groups)
            {
                Member first = group.First();
                IReadOnlyList<LeagueRow> rows = first.TableOf(kind).Rows;
                string name = LeagueItems.OfGroup(first.GroupOf(kind));
                bool sameRows = group.All(member => LeagueReplies.SameRows(member.TableOf(kind), first.TableOf(kind)));
                bool eachOnce = group.All(member => rows.Count(row => row.Badge == member.Badge) == 1);
                _report.Expect(sameRows && eachOnce,
                    "the " + Count(group.Count()) + " bots of " + name + " are shown the same rows, each bot's once",
                    LeagueReplies.Describe(first.TableOf(kind)));
                _report.Expect(rows.Count <= MostAfterARush(kind),
                    name + " holds " + Count(rows.Count) + " players, no more than a group's " + Count(LeagueRules.GroupSize(kind))
                    + " and the " + Count(PartNumber.Count - 1) + " more a rush can add",
                    Count(rows.Count) + " rows");
            }

            int[] numbers = groups.Select(group => group.Key).ToArray();
            bool follow = numbers.Length == 0 || numbers[^1] - numbers[0] + 1 == numbers.Length;
            string joined = string.Join(", ", groups.Select(group => "group " + Count(group.Key) + " (" + Count(group.Count()) + " bots)"));
            _report.Expect(follow, "the groups of " + KindWord(kind) + " the bots joined follow each other: " + joined, joined);
        }

        private Task<Reply> GetLeagueAsync(TestPlayer bot, TimedCalls calls) =>
            calls.TimeAsync(() => _ugs.CallAsync(bot, ModuleCall.GetLeagueFunction, new JObject { [ModuleCall.MonthParameter] = true }));

        private async Task<RecordRead> RecordOfAsync(TestPlayer bot) => RecordRead.In(await _ugs.ItemsAsync(bot, "protected/"));

        private static string KindWord(LeagueKind kind) => kind == LeagueKind.Weekly ? "the week" : "the month";

        private static string Count(int value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>A counted bot once every bot has joined: its name, its groups of the week and the month, and its standings in each.</summary>
        private sealed record Member(
            TestPlayer Bot, PlayerBadge Badge, LeagueGroup WeekGroup, LeagueGroup MonthGroup, LeagueTable.Standings WeekTable, LeagueTable.Standings MonthTable)
        {
            public LeagueGroup GroupOf(LeagueKind kind) => kind == LeagueKind.Weekly ? WeekGroup : MonthGroup;

            public LeagueTable.Standings TableOf(LeagueKind kind) => kind == LeagueKind.Weekly ? WeekTable : MonthTable;
        }
    }
}
