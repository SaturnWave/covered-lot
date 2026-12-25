using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The check of the players' module (docs/live-server.md), which the version in the store calls. It is built from the code of
    /// the tests' module, whose live check tries what each function does. Here one new test player sees that it answers, and finds
    /// its indexes, by calls that leave the players' own figures and pools as they are: it only looks at the day, asks for the
    /// league, the duels and the rating board of one who has played nothing, and sends what is refused; it opens no day and no
    /// duel. SubmitWin is not there, and the schedules' functions are denied. Then it sends each module a copy of its progress:
    /// each keeps its own beside the other's, and DeleteMyData takes that of its own module alone.
    /// </summary>
    public sealed class PlayersModuleCheck
    {
        /// <summary>The key under which the players' module keeps the copy, as <see cref="StoredCopy.Key"/> is the tests' module's.</summary>
        public const string PlayersCopyKey = StoredNames.OtherStart + "progress";

        private readonly UgsRest _ugs;
        private readonly TestPlayers _players;
        private readonly CheckReport _report;

        public PlayersModuleCheck(UgsRest ugs, TestPlayers players, CheckReport report)
        {
            _ugs = ugs;
            _players = players;
            _report = report;
        }

        /// <param name="campaignWin">The record of a level won in the campaign, which is no attempt at a day's lot or a duel.</param>
        public async Task RunAsync(string campaignWin)
        {
            TestPlayer player = await _players.SignUpAsync();
            await ExpectNothingPlayedAsync(player);
            await ExpectRefusedAsync(player, campaignWin);
            foreach (string function in new[] { LeagueCleanup.FunctionName, DuelCleanup.FunctionName, RequestedDeletions.FunctionName })
            {
                await ScheduledFunctions.ExpectDeniedAsync(_ugs, player, GameModule.Players, function, _report);
            }

            await ExpectApartAsync(player);
        }

        /// <summary>What the module shows one who has played nothing, from the pool, the league's, the duels' and the index's items.</summary>
        private async Task ExpectNothingPlayedAsync(TestPlayer player)
        {
            Reply day = await CallAsync(player, ModuleCall.GetDailyFunction, new JObject { [ModuleCall.LookParameter] = true });
            _report.Expect(DailyReplies.IsNoBoard(day), "a look at the day shows " + player + " no lot, as it has not opened it", day);

            Reply league = await CallAsync(player, ModuleCall.GetLeagueFunction, new JObject { [ModuleCall.MonthParameter] = true });
            _report.Expect(
                LeagueReplies.AnswerIn(league).TryGet(out LeagueAnswer? tables) && LeagueReplies.IsNotStarted(tables, withMonth: true),
                "neither the week's table nor the month's has started for " + player, league);

            Reply duels = await CallAsync(player, ModuleCall.GetDuelsFunction, new JObject());
            _report.Expect(DuelCalls.ShowsNoDuel(duels), "GetDuels answers " + player + " the starting rating, with no attempt and no result", duels);

            Reply board = await CallAsync(player, ModuleCall.GetRatingBoardFunction, new JObject());
            _report.Expect(
                DuelCalls.ShowsUnsettled(board, DuelCalls.StartShown), "GetRatingBoard answers " + player + " the board's top, not on the board itself", board);
        }

        /// <summary>What the module refuses without a word written, and what it does not have.</summary>
        private async Task ExpectRefusedAsync(TestPlayer player, string campaignWin)
        {
            var record = new JObject { [ModuleCall.RecordParameter] = campaignWin };

            Reply daily = await CallAsync(player, ModuleCall.SubmitDailyFunction, record);
            _report.Expect(DailyReplies.IsRefusedAs(daily, DailyRefusal.NotDaily), "a campaign's win is refused as no attempt at the day's lot", daily);

            Reply duel = await CallAsync(player, ModuleCall.SubmitDuelFunction, record);
            _report.Expect(
                DuelCalls.RecordAnswerIn(duel).TryGet(out DuelRecordAnswer? sent) && sent is DuelRecordAnswer.Refused { Reason: DuelRefusal.NotDuel },
                "a campaign's win is refused as no attempt at a duel", duel);

            Reply join = await CallAsync(player, ModuleCall.JoinFriendDuelFunction, new JObject { [ModuleCall.CodeParameter] = FriendCodes.New().Text });
            _report.Expect(
                DuelCalls.JoinIn(join).TryGet(out DuelJoinAnswer? joined) && joined is DuelJoinAnswer.Refused { Reason: DuelJoinRefusal.UnknownCode },
                "a code that no duel has is refused", join);

            Reply replays = await CallAsync(player, ModuleCall.GetDuelFunction, new JObject { [ModuleCall.DuelParameter] = DuelRecords.NoDuelHex });
            _report.Expect(
                DuelCalls.ReplaysIn(replays).TryGet(out DuelReplaysAnswer? shown) && shown is DuelReplaysAnswer.Unknown,
                "a duel that nobody plays is not known", replays);

            Reply win = await CallAsync(player, ModuleCall.SubmitWinFunction, record);
            _report.Expect(ModuleRefusal.SaysTooOld((long)win.Status, win.Text), "SubmitWin is not there (" + win.StatusAndCode() + ")", win);
        }

        /// <summary>The two modules' copies of the one player's progress: apart from each other, and each deleted by its own module.</summary>
        private async Task ExpectApartAsync(TestPlayer player)
        {
            var here = new ProgressCalls(_ugs, GameModule.Players);
            var there = new ProgressCalls(_ugs, GameModule.Tests);

            Reply kept = await here.KeepAsync(player, ProgressCalls.OnePhone);
            _report.Expect(ProgressCalls.Holds(kept, ProgressCalls.OnePhone), "the players' module keeps the copy sent to it", kept);
            Reply keptThere = await there.KeepAsync(player, ProgressCalls.AnotherPhone);
            _report.Expect(ProgressCalls.Holds(keptThere, ProgressCalls.AnotherPhone), "the tests' module keeps the one sent to it, and knows of no other", keptThere);
            await ExpectItemsAsync(player, "each module keeps the player's copy under a name of its own", StoredCopy.Key, PlayersCopyKey);

            Reply deleted = await CallAsync(player, ModuleCall.DeleteMyDataFunction, new JObject());
            _report.Expect(deleted.Status == HttpStatusCode.OK, "DeleteMyData of the players' module is done", deleted);
            await ExpectItemsAsync(player, "it takes that module's item alone", StoredCopy.Key);
            Reply after = await there.GetAsync(player);
            _report.Expect(ProgressCalls.Holds(after, ProgressCalls.AnotherPhone), "the tests' module still answers its copy", after);
        }

        /// <summary>The player's Protected items are those under the keys, and no others.</summary>
        private async Task ExpectItemsAsync(TestPlayer player, string expectation, params string[] keys)
        {
            Reply items = await _ugs.ItemsAsync(player, "protected/");
            IEnumerable<string?> found = items.Results()?.Select(item => (string?)item["key"]) ?? Array.Empty<string>();
            _report.Expect(
                items.Status == HttpStatusCode.OK && found.Order(StringComparer.Ordinal).SequenceEqual(keys.Order(StringComparer.Ordinal), StringComparer.Ordinal),
                expectation, items);
        }

        private Task<Reply> CallAsync(TestPlayer player, string function, JObject parameters) => _ugs.CallAsync(player, GameModule.Players, function, parameters);
    }
}
