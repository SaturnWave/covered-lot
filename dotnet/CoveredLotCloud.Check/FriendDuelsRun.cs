using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The friend duels' run (docs/duel-server.md sections 9 and 12), which makes the longest duel records there can be: two
    /// test players, a host and a friend, play friend duels one after another, as two friends may, each conceding after a
    /// move; the friend plays each duel while the host opens the next, so both write the host's record at once. Then the host
    /// leaves as many results waiting as a player may, and an attempt open in one more duel of the friend's. The program's
    /// deletion of the two, which follows every run, then shows how long DeleteMyData takes for such records, against the 15
    /// seconds Cloud Code gives a call.
    /// </summary>
    public sealed class FriendDuelsRun
    {
        private readonly TestPlayers _players;
        private readonly CheckReport _report;
        private readonly DuelCalls _calls;
        private readonly TimedCalls _create = new(ModuleCall.CreateFriendDuelFunction);
        private readonly TimedCalls _join = new(ModuleCall.JoinFriendDuelFunction);
        private readonly TimedCalls _submit = new(ModuleCall.SubmitDuelFunction);
        private readonly TimedCalls _get = new(ModuleCall.GetDuelsFunction);

        public FriendDuelsRun(UgsRest ugs, TestPlayers players, MadeItems items, CheckReport report)
        {
            _players = players;
            _report = report;
            _calls = new DuelCalls(ugs, items);
        }

        /// <summary>The run with this many friend duels played to their end.</summary>
        public async Task RunAsync(int count)
        {
            TestPlayer host = await _players.SignUpAsync();
            TestPlayer friend = await _players.SignUpAsync();
            await PlayAsync(host, friend, count);
            await ExpectDrawnAsync(host, count);
            await ExpectDrawnAsync(friend, count);
            await LeaveTheMostAsync(host, friend);
            foreach (TimedCalls calls in new[] { _create, _join, _submit, _get })
            {
                Console.WriteLine(calls);
            }
        }

        /// <summary>The duels, the friend playing each one while the host opens and plays the next.</summary>
        private async Task PlayAsync(TestPlayer host, TestPlayer friend, int count)
        {
            FriendCode code = await HostAsync(host);
            for (int next = 2; next <= count; next++)
            {
                Task<FriendCode> hosted = HostAsync(host);
                await Task.WhenAll(hosted, JoinAsync(friend, code));
                code = await hosted;
            }

            await JoinAsync(friend, code);
        }

        /// <summary>A friend duel the player opens and concedes: the code its friend takes it by.</summary>
        private async Task<FriendCode> HostAsync(TestPlayer host)
        {
            DuelAttempt attempt = await CreateAsync(host);
            Reply reply = await SubmitConcededAsync(host, attempt);
            return DuelCalls.RecordAnswerIn(reply).TryGet(out DuelRecordAnswer? answer)
                && answer is DuelRecordAnswer.Waiting { Result: { Kind: DuelKind.Friend } waiting } && waiting.Duel.Equals(attempt.Board.Duel)
                && waiting.Code.TryGet(out FriendCode? code)
                    ? code
                    : throw BrokenOff("SubmitDuel has the host's friend duel wait with a code", reply);
        }

        private async Task<DuelAttempt> CreateAsync(TestPlayer host)
        {
            Reply reply = await _create.TimeAsync(() => _calls.CreateFriendAsync(host));
            return DuelCalls.StartedIn(reply).TryGet(out DuelAttempt? attempt) && attempt is { Kind: DuelKind.Friend, Seat: DuelSeat.First }
                ? attempt
                : throw BrokenOff("CreateFriendDuel gives the host a new friend duel to play first", reply);
        }

        /// <summary>The friend takes the code's duel and concedes it, which ends it as a draw: two attempts that are not wins.</summary>
        private async Task JoinAsync(TestPlayer friend, FriendCode code)
        {
            Reply reply = await SubmitConcededAsync(friend, await TakeAsync(friend, code));
            if (!DuelCalls.RecordAnswerIn(reply).TryGet(out DuelRecordAnswer? answer) || answer is not DuelRecordAnswer.Ended { Result.Outcome: DuelOutcome.Drawn })
            {
                throw BrokenOff("SubmitDuel ends the friend duel as a draw", reply);
            }
        }

        private async Task<DuelAttempt> TakeAsync(TestPlayer player, FriendCode code)
        {
            Reply reply = await _join.TimeAsync(() => _calls.JoinFriendAsync(player, code));
            return DuelCalls.JoinIn(reply).TryGet(out DuelJoinAnswer? answer) && answer is DuelJoinAnswer.Playing { Attempt: { Seat: DuelSeat.Second } attempt }
                ? attempt
                : throw BrokenOff("JoinFriendDuel gives the player the code's duel to play second", reply);
        }

        private Task<Reply> SubmitConcededAsync(TestPlayer player, DuelAttempt attempt) =>
            _submit.TimeAsync(() => _calls.SubmitAsync(player, DuelRecords.Of(attempt.Board).Conceded));

        /// <summary>GetDuels shows the player this many drawn friend duels, with none waiting and no attempt open.</summary>
        private async Task ExpectDrawnAsync(TestPlayer player, int count)
        {
            Reply reply = await _get.TimeAsync(() => _calls.GetDuelsAsync(player));
            bool held = DuelCalls.DuelsIn(reply).TryGet(out DuelsAnswer? duels)
                && !duels.Open.HasValue && duels.Waiting.Count == 0 && duels.Results.Count == count
                && duels.Results.All(result => result is DuelResult.Played { Kind: DuelKind.Friend, Outcome: DuelOutcome.Drawn });
            _report.Expect(held, "GetDuels shows " + player + " " + count.ToString(CultureInfo.InvariantCulture) + " drawn friend duels, none waiting and none open", reply);
        }

        /// <summary>
        /// The host's results waiting for a friend, as many as a player may have, and its attempt open in a duel of the friend's:
        /// a player with so many waiting opens no duel of their own.
        /// </summary>
        private async Task LeaveTheMostAsync(TestPlayer host, TestPlayer friend)
        {
            for (int waiting = 1; waiting <= DuelRules.MostWaiting; waiting++)
            {
                await HostAsync(host);
            }

            await TakeAsync(host, await HostAsync(friend));
        }

        /// <summary>The expectation noted as failed, and the exception that breaks the run off.</summary>
        private CheckBrokeOffException BrokenOff(string expectation, Reply seen)
        {
            _report.Expect(false, expectation, seen);
            return new CheckBrokeOffException("The friend duels cannot go on.");
        }
    }
}
