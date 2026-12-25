using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's league steps (docs/league-server.md section 8), after the Daily Lot's, whose first test player has
    /// a counted daily. A newcomer with no daily is answered that neither table has started. The first player is answered
    /// the standings of their groups of this week and this month, their row at their day's points, and their record lists
    /// both groups under their row's name; asked without the month, the answer holds the week's table alone. A rival who
    /// wins today's board joins too: where their arrivals fall in one group, both are shown the same rows, each the
    /// other's among them. The rival chooses a sign, which its next GetLeague stands beside its name for both players,
    /// and takes it away again. The rival then leaves: the first player's tables lose its rows, and its record keeps its
    /// groups, so that coming back puts it in the same ones. A second leave, whose keys are gone, answers 200; DeleteMyData
    /// after it deletes all the rival's data, and GetLeague then answers the rival that neither table has started. Last, a
    /// player's call to CloseLeagues is denied by its access rule. A step whose answer the next steps need breaks the
    /// steps off when it fails.
    /// </summary>
    public sealed class LeagueCheck
    {
        private const string DayTurned = "The UTC day turned during the league's steps; run the check again.";

        private static readonly LeagueKind[] Kinds = { LeagueKind.Weekly, LeagueKind.Monthly };

        private readonly UgsRest _ugs;
        private readonly TestPlayers _players;
        private readonly CheckReport _report;

        public LeagueCheck(UgsRest ugs, TestPlayers players, CheckReport report)
        {
            _ugs = ugs;
            _players = players;
            _report = report;
        }

        /// <summary>The steps around the first test player, whose daily the Daily Lot's steps counted today.</summary>
        public async Task RunAsync(TestPlayer first)
        {
            DailyDay today = DailyDay.Today(TimeProvider.System);

            TestPlayer newcomer = await _players.SignUpAsync();
            await ExpectNotStartedAsync(newcomer, "a player with no daily");

            LeaguePoints firstPoints = await CountedPointsAsync(first);
            LeagueAnswer firstAnswer = await ExpectStandingsAsync(first, firstPoints, today, withMonth: true);
            Joined firstJoined = await ExpectJoinedAsync(first, firstAnswer, today);
            await ExpectStandingsAsync(first, firstPoints, today, withMonth: false);

            TestPlayer rival = await _players.SignUpAsync();
            LeaguePoints rivalPoints = await WinTodayAsync(rival, today);
            LeagueAnswer rivalAnswer = await ExpectStandingsAsync(rival, rivalPoints, today, withMonth: true);
            Joined rivalJoined = await ExpectJoinedAsync(rival, rivalAnswer, today);
            await ExpectSideBySideAsync(first, firstJoined, rivalJoined, rivalAnswer);
            await ExpectSignsAsync(first, firstJoined, rival, rivalJoined);

            await ExpectLeftAsync(first, rival, rivalJoined);
            await new CloudSaveDeletion(_ugs, _report).RunAsync(rival);
            await ExpectNotStartedAsync(rival, "the rival, once DeleteMyData has deleted its daily,");
            await ScheduledFunctions.ExpectDeniedAsync(_ugs, first, GameModule.Tests, LeagueCleanup.FunctionName, _report);

            if (DailyDay.Today(TimeProvider.System) != today)
            {
                throw new CheckBrokeOffException(DayTurned);
            }
        }

        private async Task ExpectNotStartedAsync(TestPlayer player, string who)
        {
            Reply reply = await GetLeagueAsync(player, withMonth: true);
            bool held = LeagueReplies.AnswerIn(reply).TryGet(out LeagueAnswer? answer) && LeagueReplies.IsNotStarted(answer, withMonth: true);
            _report.Expect(held, "GetLeague answers " + who + " (" + player + ") that neither table has started, with no result", reply);
        }

        /// <summary>The points of the player's counted daily today, as GetDaily serves it; breaks the steps off when it is not counted.</summary>
        private async Task<LeaguePoints> CountedPointsAsync(TestPlayer player)
        {
            Reply reply = await _ugs.CallAsync(player, ModuleCall.GetDailyFunction, new JObject());
            if (!DailyReplies.CountedDayIn(reply).TryGet(out DailyAnswer.Counted? counted))
            {
                _report.Expect(false, "GetDaily serves " + player + " its counted daily, the league's way in", reply);
                throw new CheckBrokeOffException("The first test player has no counted daily, so the league's steps cannot run.");
            }

            return LeaguePoints.Of(counted.Result);
        }

        /// <summary>The player opens today's board and sends the par path's win, which must be counted: its points.</summary>
        private async Task<LeaguePoints> WinTodayAsync(TestPlayer player, DailyDay today)
        {
            Reply opened = await _ugs.CallAsync(player, ModuleCall.GetDailyFunction, new JObject());
            if (!DailyReplies.OpenIn(opened).TryGet(out ServedBoard? board))
            {
                _report.Expect(false, "GetDaily opens today's board for " + player, opened);
                throw new CheckBrokeOffException("GetDaily did not open today's board for the league's rival.");
            }

            if (DailyRecords.DayOf(board) != today)
            {
                throw new CheckBrokeOffException(DayTurned);
            }

            DailyRecords records = DailyRecords.Of(board);
            Reply sent = await _ugs.CallAsync(player, ModuleCall.SubmitDailyFunction, new JObject { [ModuleCall.RecordParameter] = records.Won });
            bool counted = DailyReplies.CountedIn(sent).TryGet(out DailyRecordAnswer.Counted? answer) && DailyResults.Same(answer.Result, records.Win);
            _report.Expect(counted, "the par path's win of " + player + " is counted", sent);
            if (!counted)
            {
                throw new CheckBrokeOffException("The league's rival has no counted daily, so it cannot join.");
            }

            return LeaguePoints.Of(records.Win);
        }

        /// <summary>
        /// GetLeague as the player, who has a counted daily today: the standings of both tables, the month's only when asked
        /// for, and no result. Breaks the steps off when the answer is not one the phone reads.
        /// </summary>
        private async Task<LeagueAnswer> ExpectStandingsAsync(TestPlayer player, LeaguePoints points, DailyDay today, bool withMonth)
        {
            Reply reply = await GetLeagueAsync(player, withMonth);
            if (!LeagueReplies.AnswerIn(reply).TryGet(out LeagueAnswer? answer))
            {
                _report.Expect(false, "GetLeague answers " + player + " as the phone reads it", reply);
                throw new CheckBrokeOffException("GetLeague gave " + player + " no answer the phone reads.");
            }

            ExpectTable(player, answer.Week, LeaguePeriod.Of(LeagueKind.Weekly, today), today, points);
            if (withMonth)
            {
                if (answer.Month.TryGet(out LeagueTable? month))
                {
                    ExpectTable(player, month, LeaguePeriod.Of(LeagueKind.Monthly, today), today, points);
                }
                else
                {
                    _report.Expect(false, "GetLeague with the month answers " + player + " the month's table", reply);
                }
            }
            else
            {
                _report.Expect(!answer.Month.HasValue, "GetLeague without the month answers " + player + " the week's table alone", reply);
            }

            _report.Expect(answer.Results.Count == 0, "GetLeague shows " + player + " no result, as none of its periods has closed", reply);
            return answer;
        }

        private void ExpectTable(TestPlayer player, LeagueTable table, LeaguePeriod period, DailyDay today, LeaguePoints points)
        {
            IReadOnlyList<string> problems = LeagueReplies.ProblemsOf(table, period, today, points);
            _report.Expect(problems.Count == 0,
                "GetLeague answers " + player + " the standings of its group of " + period.Key + ", its row at " + points
                + " points, each row at the place its points give",
                string.Join("; ", problems) + " (" + LeagueReplies.Describe(table) + ")");
        }

        /// <summary>
        /// The player's league record lists its groups of today's week and month under the name of its row in the answer.
        /// Breaks the steps off when it does not, as the next steps need the groups.
        /// </summary>
        private async Task<Joined> ExpectJoinedAsync(TestPlayer player, LeagueAnswer answer, DailyDay today)
        {
            RecordRead record = await RecordOfAsync(player);
            string expectation = "the record " + LeagueRecord.Key + " of " + player + " lists its groups of this week and this month, under its row's name";
            if (record.Record.TryGet(out LeagueRecord? read)
                && read.Badge.TryGet(out PlayerBadge badge)
                && read.GroupIn(LeaguePeriod.Of(LeagueKind.Weekly, today)).TryGet(out LeagueGroup? week)
                && read.GroupIn(LeaguePeriod.Of(LeagueKind.Monthly, today)).TryGet(out LeagueGroup? month)
                && LeagueReplies.OwnRowIn(answer.Week).TryGet(out LeagueRow? row)
                && row.Badge == badge)
            {
                _report.Expect(true, expectation, "");
                return new Joined(badge.Name, week, month);
            }

            _report.Expect(false, expectation, record.Seen);
            throw new CheckBrokeOffException("The record of " + player + " does not list its groups.");
        }

        /// <summary>
        /// Once the rival has joined, the first player's tables and the rival's: each holds the other's row where their
        /// arrivals fall in one group, and neither does where they do not.
        /// </summary>
        private async Task ExpectSideBySideAsync(TestPlayer first, Joined firstJoined, Joined rivalJoined, LeagueAnswer rivalAnswer)
        {
            Reply reply = await GetLeagueAsync(first, withMonth: true);
            if (!LeagueReplies.AnswerIn(reply).TryGet(out LeagueAnswer? firstAnswer))
            {
                _report.Expect(false, "GetLeague answers " + first + " as the phone reads it, once the rival has joined", reply);
                return;
            }

            foreach (LeagueKind kind in Kinds)
            {
                LeagueTable firstTable = TableOf(firstAnswer, kind);
                LeagueTable rivalTable = TableOf(rivalAnswer, kind);
                LeagueGroup group = firstJoined.GroupOf(kind);
                bool together = group == rivalJoined.GroupOf(kind);
                bool firstHoldsRival = LeagueReplies.HoldsName(firstTable, rivalJoined.Name);
                bool rivalHoldsFirst = LeagueReplies.HoldsName(rivalTable, firstJoined.Name);
                string seen = LeagueReplies.Describe(firstTable) + " | " + LeagueReplies.Describe(rivalTable);
                if (together)
                {
                    _report.Expect(firstHoldsRival && rivalHoldsFirst && LeagueReplies.SameRows(firstTable, rivalTable),
                        "the first test player and the rival share the group " + LeagueItems.OfGroup(group)
                        + ", so both are shown the same rows, each the other's among them", seen);
                }
                else
                {
                    _report.Expect(!firstHoldsRival && !rivalHoldsFirst,
                        "the rival's arrival started the next group of " + group.Period.Key + ", so neither table holds the other's row", seen);
                }
            }
        }

        /// <summary>
        /// The rival chooses a sign, then none. Each time its next GetLeague shows the choice beside its own name in both
        /// tables, and the first player's tables show it where the two share a group.
        /// </summary>
        private async Task ExpectSignsAsync(TestPlayer first, Joined firstJoined, TestPlayer rival, Joined rivalJoined)
        {
            foreach (Option<PlayerSign> sign in new[] { Option.Some(PlayerSign.Moon), Option.None<PlayerSign>() })
            {
                string choice = LeagueAnswerJson.ChoiceOf(sign);
                Reply chosen = await _ugs.CallAsync(rival, ModuleCall.ChooseSignFunction, new JObject { [ModuleCall.SignParameter] = choice });
                _report.Expect(chosen.Status == HttpStatusCode.OK, "ChooseSign answers " + rival + " 200 for the sign " + choice, chosen);

                var badge = new PlayerBadge(rivalJoined.Name, sign);
                Reply toRival = await GetLeagueAsync(rival, withMonth: true);
                bool rivalSees = LeagueReplies.AnswerIn(toRival).TryGet(out LeagueAnswer? rivalAnswer)
                    && Kinds.All(kind => LeagueReplies.HoldsBadge(TableOf(rivalAnswer, kind), badge));
                _report.Expect(rivalSees, "the next GetLeague of " + rival + " shows the sign " + choice + " beside its name in both tables", toRival);

                Reply toFirst = await GetLeagueAsync(first, withMonth: true);
                bool firstSees = LeagueReplies.AnswerIn(toFirst).TryGet(out LeagueAnswer? firstAnswer)
                    && Kinds.All(kind => LeagueReplies.HoldsBadge(TableOf(firstAnswer, kind), badge) == (firstJoined.GroupOf(kind) == rivalJoined.GroupOf(kind)));
                _report.Expect(firstSees, "the tables of " + first + " show the rival's sign " + choice + " where the two share a group", toFirst);
            }
        }

        /// <summary>
        /// The rival leaves: its rows go from the first player's tables, its record keeps its groups, and a second leave,
        /// whose keys are gone, answers 200 too.
        /// </summary>
        private async Task ExpectLeftAsync(TestPlayer first, TestPlayer rival, Joined rivalJoined)
        {
            Reply left = await LeaveAsync(rival);
            _report.Expect(left.Status == HttpStatusCode.OK, "LeaveLeague answers " + rival + " 200", left);

            Reply reply = await GetLeagueAsync(first, withMonth: true);
            bool gone = LeagueReplies.AnswerIn(reply).TryGet(out LeagueAnswer? answer)
                && !LeagueReplies.HoldsName(answer.Week, rivalJoined.Name)
                && answer.Month.TryGet(out LeagueTable? monthTable) && !LeagueReplies.HoldsName(monthTable, rivalJoined.Name);
            _report.Expect(gone, "once the rival has left, neither table of " + first + " holds its row", reply);

            RecordRead record = await RecordOfAsync(rival);
            bool kept = record.Record.TryGet(out LeagueRecord? read)
                && read.GroupIn(rivalJoined.Week.Period).TryGet(out LeagueGroup? weekGroup) && weekGroup == rivalJoined.Week
                && read.GroupIn(rivalJoined.Month.Period).TryGet(out LeagueGroup? monthGroup) && monthGroup == rivalJoined.Month;
            _report.Expect(kept, "the rival's record keeps its groups after it left, so that coming back puts it in the same ones", record.Seen);

            Reply again = await LeaveAsync(rival);
            _report.Expect(again.Status == HttpStatusCode.OK, "a second LeaveLeague of " + rival + ", whose keys are gone, answers 200", again);
        }

        /// <summary>The player's league record, as a read of their Protected items finds it.</summary>
        private async Task<RecordRead> RecordOfAsync(TestPlayer player) => RecordRead.In(await _ugs.ItemsAsync(player, "protected/"));

        private Task<Reply> GetLeagueAsync(TestPlayer player, bool withMonth) =>
            _ugs.CallAsync(player, ModuleCall.GetLeagueFunction, new JObject { [ModuleCall.MonthParameter] = withMonth });

        private Task<Reply> LeaveAsync(TestPlayer player) => _ugs.CallAsync(player, ModuleCall.LeaveLeagueFunction, new JObject());

        private static LeagueTable TableOf(LeagueAnswer answer, LeagueKind kind) =>
            kind == LeagueKind.Weekly ? answer.Week
            : answer.Month.TryGet(out LeagueTable? month) ? month
            : throw new CheckBrokeOffException("An answer asked with the month holds no month's table.");

        /// <summary>A player as their record lists them in the league: their name, and their groups of this week and this month.</summary>
        private sealed record Joined(LeagueName Name, LeagueGroup Week, LeagueGroup Month)
        {
            public LeagueGroup GroupOf(LeagueKind kind) => kind == LeagueKind.Weekly ? Week : Month;
        }
    }
}
