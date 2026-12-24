using System;
using System.Globalization;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The live check's friend duel steps (docs/duel-server.md section 12), for two new test players, the host and the friend.
    /// The host's CreateFriendDuel opens a friend duel, which it plays first, due 24 hours later, and a second resumes the same
    /// attempt. The friend is refused a code no duel has. The host's win along the par path then waits with the duel's code,
    /// which GetDuels shows too; no player can read the code's item, and the host is refused its own code. The friend's
    /// JoinFriendDuel with the code gives it the same board to play second, and resumes that attempt when it is called again;
    /// the host's waiting result then shows no code. The friend's concession ends the duel: its answer shows the host's win,
    /// name and replay and no rating change, GetDuels shows each player the result, as seen to the friend and as new to the
    /// host, both with their ratings as they started, the friend is refused the code it used, and it hears the host's line.
    /// Last, the host deletes its online data (docs/duel-server.md section 9) with a duel in every stage: the ended one; a
    /// second, which the friend plays; a third, which waits for a friend; and a fourth, which it plays itself. GetDuels then
    /// shows the friend the second withdrawn, as new, with no attempt open, and the ended one without the host's name. The
    /// friend's attempt and the codes of the second and the third are refused, GetDuel shows the friend its own replay of the
    /// ended duel alone, and there is nobody left in it to block or to say a line to. That no item of these duels is left once the friend's data is
    /// deleted too, tools/cloud-check.sh looks itself (<see cref="MadeItems"/>).
    /// </summary>
    public sealed class FriendDuelCheck
    {
        private readonly UgsRest _ugs;
        private readonly DuelCalls _calls;
        private readonly DuelExpectations _expect;
        private readonly DuelLinesCheck _lines;
        private readonly TestPlayers _players;
        private readonly CheckReport _report;

        public FriendDuelCheck(UgsRest ugs, TestPlayers players, MadeItems items, CheckReport report)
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
            TestPlayer host = await _players.SignUpAsync();
            TestPlayer friend = await _players.SignUpAsync();

            DateTimeOffset asked = DateTimeOffset.UtcNow;
            DuelAttempt opened = await CreateAsync(host, "opens a friend duel, which it plays first", IsToPlayFirst);
            ExpectDue(host, opened, asked, DateTimeOffset.UtcNow);
            await CreateAsync(host, "resumes its open attempt", attempt => DuelCalls.SameAttempt(attempt, opened));
            await ExpectRefusedAsync(friend, FriendCodes.New(), DuelJoinRefusal.UnknownCode, "a code no duel has");

            DuelRecords records = DuelRecords.Of(opened.Board);
            FriendCode code = await ExpectCodeAsync(host, opened.Board.Duel, records);
            await ExpectWaitingAsync(host, opened.Board.Duel, Option.Some(code), "with the code its answer showed");
            await new GameDataProbes(_ugs, _report).RunAsync(friend, GameDataProbes.OfCode(code));
            await ExpectRefusedAsync(host, code, DuelJoinRefusal.OwnCode, "its own code");

            asked = DateTimeOffset.UtcNow;
            DuelAttempt joined = await JoinAsync(friend, code, "gives it the host's board to play second", attempt => IsToPlaySecond(attempt, opened));
            ExpectDue(friend, joined, asked, DateTimeOffset.UtcNow);
            await JoinAsync(friend, code, "called again resumes that attempt", attempt => DuelCalls.SameAttempt(attempt, joined));
            await ExpectWaitingAsync(host, opened.Board.Duel, Option.None<FriendCode>(), "without the code, since the friend took the duel");

            PlayerBadge hostBadge = await _calls.BadgeOfAsync(host);
            PlayerBadge friendBadge = await _calls.BadgeOfAsync(friend);
            await ExpectEndedAsync(friend, opened.Board.Duel, records, hostBadge);
            await ExpectResultAsync(friend, opened.Board.Duel, DuelOutcome.Lost, hostBadge, isNew: false);
            await ExpectResultAsync(host, opened.Board.Duel, DuelOutcome.Won, friendBadge, isNew: true);
            await ExpectRefusedAsync(friend, code, DuelJoinRefusal.Taken, "the code it used");
            await _lines.OneIsHeardAsync(host, friend, opened.Board.Duel);
            await ExpectDeletionAsync(host, friend, opened.Board, records);
        }

        /// <summary>The host's deletion with a duel in every stage, and what the friend then sees of them.</summary>
        private async Task ExpectDeletionAsync(TestPlayer host, TestPlayer friend, DuelBoard ended, DuelRecords endedRecords)
        {
            DuelAttempt played = await CreateAsync(host, "opens a second friend duel", IsToPlayFirst);
            DuelRecords records = DuelRecords.Of(played.Board);
            FriendCode playedCode = await ExpectCodeAsync(host, played.Board.Duel, records);
            await JoinAsync(friend, playedCode, "gives it the second duel's board to play", attempt => IsToPlaySecond(attempt, played));
            DuelAttempt waiting = await CreateAsync(host, "opens a third friend duel", IsToPlayFirst);
            FriendCode waitingCode = await ExpectCodeAsync(host, waiting.Board.Duel, DuelRecords.Of(waiting.Board));
            await CreateAsync(host, "opens a fourth friend duel, which it does not send", IsToPlayFirst);

            await new CloudSaveDeletion(_ugs, _report).RunAsync(host);
            await ExpectWithdrawnAsync(friend, played.Board.Duel, ended.Duel);
            await _expect.RefusedAsync(friend, records.Won, DuelRefusal.UnknownDuel, "its attempt in the duel the host's deletion withdrew");
            await ExpectRefusedAsync(friend, playedCode, DuelJoinRefusal.UnknownCode, "the code of the duel it was playing");
            await ExpectRefusedAsync(friend, waitingCode, DuelJoinRefusal.UnknownCode, "the code of the duel that waited");
            await _expect.ReplaysAsync(
                friend, ended, mine: Option.Some(endedRecords.Conceded), theirs: Option.None<string>(), "its own replay of the ended duel alone, the host's deleted");
            await _expect.BlockAsync(friend, ended.Duel, DuelBlockKind.Unknown, "the ended duel, whose host deleted its data");
            await _lines.AfterTheDeletionAsync(friend, ended.Duel);
        }

        /// <summary>
        /// GetDuels of the friend once the host deleted its data: no attempt open; the duel it was playing withdrawn, as new, its
        /// attempt not sent; and the duel that had ended, without the host's name.
        /// </summary>
        private async Task ExpectWithdrawnAsync(TestPlayer player, DuelId played, DuelId ended)
        {
            Reply reply = await _calls.GetDuelsAsync(player);
            bool held = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? duels)
                && !duels.Open.HasValue && duels.Waiting.Count == 0 && duels.Results.Count == 2
                && duels.Results[0] is DuelResult.Withdrawn { IsNew: true, Kind: DuelKind.Friend, Mine: DuelPlay.Unsent } withdrawn && withdrawn.Duel.Equals(played)
                && duels.Results[1] is DuelResult.Played { IsNew: false } result && ResultHolds(result, ended, DuelOutcome.Lost, Option.None<PlayerBadge>());
            _report.Expect(held, "GetDuels shows " + player + " the duel it was playing withdrawn, as new, with no attempt open, and the ended one without the host's name", reply);
        }

        /// <summary>Whether the attempt is the first of a friend duel.</summary>
        private static bool IsToPlayFirst(DuelAttempt attempt) => attempt.Kind == DuelKind.Friend && attempt.Seat == DuelSeat.First;

        /// <summary>Whether the attempt is the second of the friend duel the host opened.</summary>
        private static bool IsToPlaySecond(DuelAttempt attempt, DuelAttempt opened) =>
            attempt.Kind == DuelKind.Friend && attempt.Seat == DuelSeat.Second && DuelCalls.SameBoard(attempt.Board, opened.Board);

        /// <summary>CreateFriendDuel as the player, whose answer must be an attempt as the check says. Breaks the steps off when it is not.</summary>
        private async Task<DuelAttempt> CreateAsync(TestPlayer player, string what, Func<DuelAttempt, bool> expected)
        {
            Reply reply = await _calls.CreateFriendAsync(player);
            return Expected(DuelCalls.StartedIn(reply), expected, "CreateFriendDuel of " + player + " " + what, reply);
        }

        /// <summary>JoinFriendDuel as the player with the code, whose answer must be an attempt as the check says. Breaks the steps off when it is not.</summary>
        private async Task<DuelAttempt> JoinAsync(TestPlayer player, FriendCode code, string what, Func<DuelAttempt, bool> expected)
        {
            Reply reply = await _calls.JoinFriendAsync(player, code);
            Option<DuelAttempt> attempt = DuelCalls.JoinIn(reply).TryGet(out DuelJoinAnswer? answer) && answer is DuelJoinAnswer.Playing playing
                ? Option.Some(playing.Attempt)
                : Option.None<DuelAttempt>();
            return Expected(attempt, expected, "JoinFriendDuel of " + player + " " + what, reply);
        }

        /// <summary>The attempt, reported as held when the check holds for it. Breaks the steps off when there is none or it is another.</summary>
        private DuelAttempt Expected(Option<DuelAttempt> read, Func<DuelAttempt, bool> expected, string expectation, Reply reply)
        {
            bool isRead = read.TryGet(out DuelAttempt? attempt);
            if (attempt is not null && expected(attempt))
            {
                _report.Expect(true, expectation, reply);
                return attempt;
            }

            if (isRead && attempt is not null)
            {
                _report.Expect(false, expectation, DuelCalls.Describe(attempt));
            }
            else
            {
                _report.Expect(false, expectation, reply);
            }

            throw new CheckBrokeOffException("The friend duel's next steps need that attempt.");
        }

        private void ExpectDue(TestPlayer player, DuelAttempt attempt, DateTimeOffset asked, DateTimeOffset answered) =>
            _report.Expect(
                DuelCalls.IsDueADayAfter(attempt, asked, answered), "the friend duel's attempt of " + player + " is due 24 hours after it opened", "due " + attempt.Due);

        private async Task ExpectRefusedAsync(TestPlayer player, FriendCode code, DuelJoinRefusal reason, string what)
        {
            Reply reply = await _calls.JoinFriendAsync(player, code);
            bool held = DuelCalls.JoinIn(reply).TryGet(out DuelJoinAnswer? answer) && answer is DuelJoinAnswer.Refused refused && refused.Reason == reason;
            _report.Expect(held, "JoinFriendDuel refuses " + player + " " + what + " as " + DuelAnswerJson.NameOf(reason), reply);
        }

        /// <summary>The host's win is counted and waits with the duel's code, the code returned. Breaks the steps off when it has none.</summary>
        private async Task<FriendCode> ExpectCodeAsync(TestPlayer player, DuelId duel, DuelRecords records)
        {
            Reply reply = await _calls.SubmitAsync(player, records.Won);
            DuelWaiting? result = DuelCalls.RecordAnswerIn(reply).TryGet(out DuelRecordAnswer? answer) && answer is DuelRecordAnswer.Waiting waiting ? waiting.Result : null;
            FriendCode? code = null;
            bool held = result is not null
                && result.Duel.Equals(duel) && result.Kind == DuelKind.Friend && DuelCalls.IsCountedAs(result.Mine, records.Win) && result.Code.TryGet(out code);
            _report.Expect(held, "SubmitDuel counts the par path's win of " + player + ", which waits for a friend with the duel's code", reply);
            return code ?? throw new CheckBrokeOffException("The host's win got no code, so no friend can take the duel.");
        }

        private async Task ExpectWaitingAsync(TestPlayer player, DuelId duel, Option<FriendCode> code, string how)
        {
            Reply reply = await _calls.GetDuelsAsync(player);
            bool held = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? duels)
                && !duels.Open.HasValue && duels.Results.Count == 0 && duels.Waiting.Count == 1
                && duels.Waiting[0].Duel.Equals(duel) && duels.Waiting[0].Kind == DuelKind.Friend && duels.Waiting[0].Code.Equals(code);
            _report.Expect(held, "GetDuels shows " + player + " its friend duel's result waiting, " + how, reply);
        }

        /// <summary>The friend's concession ends the duel, its answer showing the host's win, name and replay, and no rating change. Breaks the steps off when it is not ended.</summary>
        private async Task ExpectEndedAsync(TestPlayer player, DuelId duel, DuelRecords records, PlayerBadge opponent)
        {
            Reply reply = await _calls.SubmitAsync(player, records.Conceded);
            DuelRecordAnswer.Ended? end = DuelCalls.RecordAnswerIn(reply).TryGet(out DuelRecordAnswer? answer) ? answer as DuelRecordAnswer.Ended : null;
            bool held = end is not null && ResultHolds(end.Result, duel, DuelOutcome.Lost, Option.Some(opponent)) && end.TheirReplay.TryGet(out string? replay) && replay == records.Won;
            _report.Expect(held, "the concession of " + player + " ends the friend duel, its answer showing the host's win, name and replay, and no rating change", reply);
            if (end is null)
            {
                throw new CheckBrokeOffException("The friend's concession did not end the duel.");
            }
        }

        private async Task ExpectResultAsync(TestPlayer player, DuelId duel, DuelOutcome outcome, PlayerBadge opponent, bool isNew)
        {
            Reply reply = await _calls.GetDuelsAsync(player);
            bool held = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? answer)
                && answer.Rating == DuelCalls.StartShown && answer.IsProvisional && !answer.Open.HasValue && answer.Waiting.Count == 0
                && answer.Results.Count == 1 && answer.Results[0] is DuelResult.Played played && played.IsNew == isNew && ResultHolds(played, duel, outcome, Option.Some(opponent));
            _report.Expect(held,
                "GetDuels shows " + player + " the friend duel's result, " + DuelAnswerJson.NameOf(outcome) + " against " + opponent + ", as "
                + (isNew ? "new" : "seen") + ", its rating still " + DuelCalls.StartShown.ToString(CultureInfo.InvariantCulture) + "?",
                reply);
        }

        /// <summary>Whether the result is the friend duel's, ended as given against the opponent with their badge, or against one who deleted their data, with no rating change.</summary>
        private static bool ResultHolds(DuelResult.Played result, DuelId duel, DuelOutcome outcome, Option<PlayerBadge> opponent) =>
            result.Duel.Equals(duel)
            && result.Kind == DuelKind.Friend
            && DuelRules.Compare(result.Mine, result.Theirs) == outcome
            && result.Opponent.Equals(opponent)
            && !result.Rating.HasValue;
    }
}
