using System;
using System.Globalization;
using System.Net;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's duel steps (docs/duel-server.md section 12), for two new test players, the first and the
    /// second. The first has no rating change, attempt or result yet, and its rating is not settled, so it is not on
    /// the rating board, whose top it still sees. It chooses a sign, which its league record keeps beside the name
    /// drawn for it. Its StartDuel opens a new duel, which it plays first, due 24 hours later; a second StartDuel
    /// resumes the same attempt, which GetDuels shows open. The second cannot read the duel's item.
    /// The module refuses the first's records in Campaign mode, of a duel nobody plays, with a changed
    /// fingerprint, with a spare and cut short; it counts the par path's win, which then waits, refuses the win sent
    /// again, shows no replay yet, and refuses the win from the second, who does not play in the duel. The second's
    /// StartDuel takes the waiting result, with the same board; its concession ends the duel, and the answer shows the
    /// first's win, name with its sign, and replay. GetDuels then shows the second the result as seen, since that answer showed it,
    /// and the first once as new, then as seen, both with their ratings changed as Glicko-2 changes them, which one
    /// duel does not settle: the rating board gives the first its new rating and no place; each is shown the other's
    /// replay, and says a ready-made line to the other (<see cref="DuelLinesCheck"/>); the second blocks the first, and nothing
    /// else, and hears it no more. Last, the first cannot read the item of its own duel
    /// record, and its call to CleanDuels is denied by its access rule. A StartDuel that gives either player another
    /// player's result, which an earlier run that broke off left waiting, or that does not give the second the first's, is
    /// played out with a concession and breaks the steps off: run the check again.
    /// </summary>
    public sealed class DuelCheck
    {
        private const string BothReplays = "both replays of the ended duel, its own and its opponent's, as they were sent";

        private readonly UgsRest _ugs;
        private readonly DuelCalls _calls;
        private readonly DuelExpectations _expect;
        private readonly DuelLinesCheck _lines;
        private readonly TestPlayers _players;
        private readonly CheckReport _report;

        public DuelCheck(UgsRest ugs, TestPlayers players, MadeItems items, CheckReport report)
        {
            _ugs = ugs;
            _calls = new DuelCalls(ugs, items);
            _expect = new DuelExpectations(_calls, report);
            _lines = new DuelLinesCheck(_calls, report);
            _players = players;
            _report = report;
        }

        public async Task RunAsync()
        {
            TestPlayer first = await _players.SignUpAsync();
            TestPlayer second = await _players.SignUpAsync();
            await ExpectNoDuelAsync(first);
            await ExpectUnsettledAsync(first, DuelCalls.StartShown);
            PlayerBadge firstBadge = await ChooseSignAsync(first, PlayerSign.Cup);

            DateTimeOffset asked = DateTimeOffset.UtcNow;
            DuelAttempt opened = await StartAsync(first, "opens a new duel, which it plays first", attempt => attempt.Kind == DuelKind.Rated && attempt.Seat == DuelSeat.First);
            _report.Expect(
                DuelCalls.IsDueADayAfter(opened, asked, DateTimeOffset.UtcNow), "the attempt of " + first + " is due 24 hours after it opened", "due " + opened.Due);
            DuelId duel = opened.Board.Duel;
            DuelRecords records = DuelRecords.Of(opened.Board);
            await StartAsync(first, "resumes its open attempt", attempt => DuelCalls.SameAttempt(attempt, opened));
            await ExpectOpenAsync(first, duel);
            await new GameDataProbes(_ugs, _report).RunAsync(second, GameDataProbes.OfDuel(duel));

            await _expect.RefusedAsync(first, records.InCampaign, DuelRefusal.NotDuel, "the win in Campaign mode");
            await _expect.RefusedAsync(first, records.OfNoDuel, DuelRefusal.UnknownDuel, "the win naming a duel nobody plays");
            await _expect.RefusedAsync(first, records.ChangedFingerprint, DuelRefusal.UnknownBoard, "the win naming a fingerprint one digit away");
            await _expect.RefusedAsync(first, records.WithASpare, DuelRefusal.InvalidReplay, "the first exit, then a spare");
            await _expect.RefusedAsync(first, records.CutShort, DuelRefusal.NotFinished, "the par path cut short");
            await ExpectWaitingAsync(first, duel, records);
            await _expect.RefusedAsync(first, records.Won, DuelRefusal.AlreadySent, "the win sent again");
            await ExpectNoReplaysAsync(first, duel);
            await _expect.RefusedAsync(second, records.Won, DuelRefusal.UnknownDuel, "the first player's win, of a duel it does not play in");

            await StartAsync(second, "takes the first player's waiting result, with its board", attempt => attempt.Seat == DuelSeat.Second && DuelCalls.SameBoard(attempt.Board, opened.Board));
            PlayerBadge secondBadge = await _calls.BadgeOfAsync(second);
            await ExpectEndedAsync(second, duel, records, firstBadge);
            await ExpectResultAsync(second, duel, DuelOutcome.Lost, firstBadge, Shown.BySubmitDuel);
            await ExpectResultAsync(first, duel, DuelOutcome.Won, secondBadge, Shown.NotYet);
            await ExpectUnsettledAsync(first, ShownAfter(DuelOutcome.Won));
            await _expect.ReplaysAsync(first, opened.Board, mine: Option.Some(records.Won), theirs: Option.Some(records.Conceded), BothReplays);
            await _expect.ReplaysAsync(second, opened.Board, mine: Option.Some(records.Conceded), theirs: Option.Some(records.Won), BothReplays);
            await _lines.EachSaysOneAsync(first, second, duel, Id(DuelRecords.NoDuelHex));
            await _expect.BlockAsync(second, duel, DuelBlockKind.Blocked, "the first player, its opponent in the duel");
            await _expect.BlockAsync(second, Id(DuelRecords.NoDuelHex), DuelBlockKind.Unknown, "the opponent of a duel it did not play");
            await _lines.AfterTheBlockAsync(first, second, duel);
            await new GameDataProbes(_ugs, _report).RunAsync(first, GameDataProbes.OfOwnDuelRecord(first.Id));
            await ScheduledFunctions.ExpectDeniedAsync(_ugs, first, DuelCleanup.FunctionName, _report);
        }

        /// <summary>GetDuels as a player with no duel yet: the starting rating, shown as provisional, and nothing else.</summary>
        private async Task ExpectNoDuelAsync(TestPlayer player)
        {
            Reply reply = await _calls.GetDuelsAsync(player);
            bool held = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? answer)
                && answer.Rating == DuelCalls.StartShown && answer.IsProvisional && !answer.Open.HasValue && answer.Waiting.Count == 0 && answer.Results.Count == 0;
            _report.Expect(held, "GetDuels answers " + player + " the starting rating " + DuelCalls.StartShown + "?, with no attempt and no result", reply);
        }

        /// <summary>GetRatingBoard as a player whose rating has not settled: the rating, shown as provisional, and no row of the player's own.</summary>
        private async Task ExpectUnsettledAsync(TestPlayer player, int rating)
        {
            Reply reply = await _calls.GetRatingBoardAsync(player);
            bool held = DuelCalls.RatingBoardIn(reply).TryGet(out RatingBoardAnswer? board)
                && board.Standing is RatingBoardStanding.Unsettled && board.Rating == rating && board.IsProvisional;
            _report.Expect(held, "GetRatingBoard answers " + player + " the board's top, not on the board itself, its rating "
                + rating.ToString(CultureInfo.InvariantCulture) + "? not settled", reply);
        }

        /// <summary>ChooseSign as the player, whose league record must then hold the sign beside a name: the badge the duels show for it from now on.</summary>
        private async Task<PlayerBadge> ChooseSignAsync(TestPlayer player, PlayerSign sign)
        {
            Reply reply = await _calls.ChooseSignAsync(player, Option.Some(sign));
            _report.Expect(reply.Status == HttpStatusCode.OK, "ChooseSign answers " + player + " 200 for the sign " + LeagueAnswerJson.NameOf(sign), reply);
            PlayerBadge badge = await _calls.BadgeOfAsync(player);
            _report.Expect(badge.Sign == Option.Some(sign), "the record " + LeagueRecord.Key + " of " + player + " holds the sign beside a name drawn for it", badge.ToString());
            return badge;
        }

        /// <summary>
        /// StartDuel as the player, whose answer must be an attempt as the check says. Breaks the steps off when it is not:
        /// an attempt of another duel is played out with a concession first, so that a run again finds it gone.
        /// </summary>
        private async Task<DuelAttempt> StartAsync(TestPlayer player, string what, Func<DuelAttempt, bool> expected)
        {
            Reply reply = await _calls.StartAsync(player);
            string expectation = "StartDuel of " + player + " " + what;
            if (!DuelCalls.StartedIn(reply).TryGet(out DuelAttempt? attempt))
            {
                _report.Expect(false, expectation, reply);
                throw new CheckBrokeOffException("StartDuel gave " + player + " no attempt to play.");
            }

            if (expected(attempt))
            {
                _report.Expect(true, expectation, reply);
                return attempt;
            }

            _report.Expect(false, expectation, DuelCalls.Describe(attempt));
            Reply played = await _calls.SubmitAsync(player, DuelRecords.Of(attempt.Board).Conceded);
            throw new CheckBrokeOffException("StartDuel gave " + player + " another attempt than the steps expect, perhaps a result an earlier run left"
                + " waiting; the check sent a concession for it (" + played.StatusAndCode() + "), so run it again.");
        }

        private async Task ExpectOpenAsync(TestPlayer player, DuelId duel)
        {
            Reply reply = await _calls.GetDuelsAsync(player);
            bool held = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? answer)
                && answer.Open.TryGet(out DuelAttempt? open) && open.Board.Duel.Equals(duel) && answer.Waiting.Count == 0 && answer.Results.Count == 0;
            _report.Expect(held, "GetDuels shows " + player + " its attempt open, and nothing waiting", reply);
        }

        /// <summary>The first player's win is counted and waits; GetDuels then shows it waiting, with nothing open.</summary>
        private async Task ExpectWaitingAsync(TestPlayer player, DuelId duel, DuelRecords records)
        {
            Reply sent = await _calls.SubmitAsync(player, records.Won);
            bool waits = DuelCalls.RecordAnswerIn(sent).TryGet(out DuelRecordAnswer? answer)
                && answer is DuelRecordAnswer.Waiting waiting && waiting.Result.Duel.Equals(duel) && DuelCalls.IsCountedAs(waiting.Result.Mine, records.Win);
            _report.Expect(waits, "SubmitDuel counts the par path's win of " + player + ", which waits for an opponent", sent);
            if (!waits)
            {
                throw new CheckBrokeOffException("The first test player's win was not counted, so no opponent can take it.");
            }

            Reply reply = await _calls.GetDuelsAsync(player);
            bool shown = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? duels)
                && !duels.Open.HasValue && duels.Waiting.Count == 1 && duels.Waiting[0].Duel.Equals(duel) && duels.Results.Count == 0;
            _report.Expect(shown, "GetDuels shows " + player + " its result waiting, with no attempt open", reply);
        }

        private async Task ExpectNoReplaysAsync(TestPlayer player, DuelId duel)
        {
            Reply reply = await _calls.GetDuelAsync(player, duel);
            bool held = DuelCalls.ReplaysIn(reply).TryGet(out DuelReplaysAnswer? answer) && answer is DuelReplaysAnswer.Unknown;
            _report.Expect(held, "GetDuel shows " + player + " no replay while its result waits", reply);
        }

        /// <summary>
        /// The second player's concession ends the duel: the answer shows the first player's win, their badge and their
        /// replay, and the second's rating changed by the loss. Breaks the steps off when it is not ended.
        /// </summary>
        private async Task ExpectEndedAsync(TestPlayer player, DuelId duel, DuelRecords records, PlayerBadge opponent)
        {
            Reply reply = await _calls.SubmitAsync(player, records.Conceded);
            DuelRecordAnswer.Ended? end = DuelCalls.RecordAnswerIn(reply).TryGet(out DuelRecordAnswer? answer) ? answer as DuelRecordAnswer.Ended : null;
            bool held = end is not null
                && ResultHolds(end.Result, duel, DuelOutcome.Lost, opponent)
                && end.TheirReplay.TryGet(out string? replay) && replay == records.Won;
            _report.Expect(held, "the concession of " + player + " ends the duel, its answer showing the first player's win, name with its sign and replay, and the loss's rating change", reply);
            if (end is null)
            {
                throw new CheckBrokeOffException("The second test player's concession did not end the duel.");
            }
        }

        /// <summary>
        /// GetDuels shows the duel's result with the rating it changed: once as new while no answer has shown it, then as seen;
        /// only as seen once the player's SubmitDuel answer showed it.
        /// </summary>
        private async Task ExpectResultAsync(TestPlayer player, DuelId duel, DuelOutcome outcome, PlayerBadge opponent, Shown shown)
        {
            int rating = ShownAfter(outcome);
            string asSeen = shown == Shown.NotYet ? "then as seen" : "as seen, since its SubmitDuel answer showed it";
            foreach (bool isNew in shown == Shown.NotYet ? new[] { true, false } : new[] { false })
            {
                Reply reply = await _calls.GetDuelsAsync(player);
                bool held = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? answer)
                    && answer.Rating == rating && answer.IsProvisional && !answer.Open.HasValue && answer.Waiting.Count == 0
                    && answer.Results.Count == 1 && answer.Results[0] is DuelResult.Played played && played.IsNew == isNew
                    && ResultHolds(played, duel, outcome, opponent);
                _report.Expect(held,
                    "GetDuels shows " + player + " the duel's result, " + DuelAnswerJson.NameOf(outcome) + " against " + opponent + ", "
                    + (isNew ? "as new" : asSeen) + ", its rating " + rating.ToString(CultureInfo.InvariantCulture) + "?",
                    reply);
            }
        }

        /// <summary>Whether the result is the duel's, ended as given against the opponent with their badge, with the rating change Glicko-2 gives.</summary>
        private static bool ResultHolds(DuelResult.Played result, DuelId duel, DuelOutcome outcome, PlayerBadge opponent) =>
            result.Duel.Equals(duel)
            && DuelRules.Compare(result.Mine, result.Theirs) == outcome
            && result.Opponent.TryGet(out PlayerBadge badge) && badge == opponent
            && result.Rating.TryGet(out DuelRatingChange change) && change.Before == DuelCalls.StartShown && change.After == ShownAfter(outcome);

        /// <summary>The rating a new player shows after one rated duel against another new player that came out as given.</summary>
        private static int ShownAfter(DuelOutcome outcome) =>
            DuelRatings.Shown(DuelRatings.After(DuelRatings.Start, Option.None<DateTimeOffset>(), Glicko2Game.Against(DuelRatings.Start, outcome), DateTimeOffset.UnixEpoch).Value);

        private static DuelId Id(string hex) => DuelId.Parse(hex).TryGet(out DuelId? duel) ? duel : throw new InvalidOperationException(hex + " is no duel's id.");

        /// <summary>Whether an answer showed the player the duel's result before their GetDuels.</summary>
        private enum Shown
        {
            /// <summary>No answer has: the first player's, whose opponent's attempt ended the duel.</summary>
            NotYet,

            /// <summary>The player's SubmitDuel answer, which ended the duel, showed it.</summary>
            BySubmitDuel,
        }
    }
}
