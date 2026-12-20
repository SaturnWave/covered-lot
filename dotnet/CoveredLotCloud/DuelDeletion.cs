using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// DeleteMyData's part for the duels (Q115, docs/duel-server.md section 9): the player leaves every duel their record
    /// lists, their opponents' records forget them, and their own record goes last, with their row of the rating board, so that
    /// a call that failed on the way goes on where it stopped when the phone asks again.
    /// An open duel is withdrawn first, void with no rating change, so that nobody takes it or sends a result to it any more; a
    /// friend duel's code leads to it no more; a duel with nobody else in it is deleted whole, and from any other go the
    /// player's id, name and replay. The rating changes their duels made stay, and so do the two plays, which no longer say
    /// whose they were.
    /// The record lists the player's last 100 results. A duel that ended before those loses the player with its item, 30 days
    /// after its end at the latest, when the hourly cleanup has its opponent forget them too (<see cref="DuelCleanup"/>).
    /// </summary>
    public sealed class DuelDeletion
    {
        private readonly IDuelStore _store;
        private readonly DuelRecords _records;

        /// <summary>The caller's player id, which the endpoint took from their token.</summary>
        private readonly string _player;

        private readonly TimeProvider _clock;

        public DuelDeletion(IDuelStore store, string player, TimeProvider clock)
        {
            _store = store;
            _records = new DuelRecords(store);
            _player = player;
            _clock = clock;
        }

        /// <summary>The player gone from their duels, from their opponents' records, and then their own record deleted; done as well when they have none.</summary>
        public async Task RunAsync()
        {
            DateTimeOffset now = DuelTimes.Now(_clock);
            DuelRecord record = (await _store.RecordAsync(_player)).Value;
            List<DuelId> listed = record.Unsettled.Concat(record.Results.Select(result => result.Duel)).ToList();
            IReadOnlyList<Option<LeftDuel>> left = await CallBatches.RunAsync(listed, duel => LeaveAsync(duel, now));
            await ForgetAsync(record, left.SelectMany(duel => duel.TryGet(out LeftDuel? one) ? new[] { one } : Array.Empty<LeftDuel>()).ToList());
            await _store.DeleteRecordAsync(_player);
        }

        /// <summary>
        /// The player taken out of the duel; the duel without them and their opponent in it. None when no opponent is left in
        /// it, its item deleted, and when it is gone already or does not name the player, as an earlier call left it.
        /// </summary>
        private async Task<Option<LeftDuel>> LeaveAsync(DuelId duel, DateTimeOffset now)
        {
            for (int attempt = 1; attempt <= Duels.DuelWriteAttempts; attempt++)
            {
                if (!(await _store.DuelAsync(duel)).TryGet(out StoredDuel? read) || !read.State.Value.SeatOf(_player).TryGet(out DuelSeat seat))
                {
                    return Option.None<LeftDuel>();
                }

                if (!(await ClosedAsync(read, now)).TryGet(out Stored<DuelState>? closed))
                {
                    continue;
                }

                if (closed.Value.Code.TryGet(out FriendCode? code))
                {
                    await _store.DeleteCodeAsync(code);
                }

                if (!closed.Value.OpponentOf(_player).TryGet(out DuelOpponent? opponent))
                {
                    await _store.DeleteDuelAsync(duel);
                    return Option.None<LeftDuel>();
                }

                await _store.DeleteSentRecordAsync(duel, seat);
                DuelState without = closed.Value.Without(_player);
                if ((await _store.TryWriteDuelAsync(duel, closed, without, Option.None<SentRecord>())).HasValue)
                {
                    return Option.Some(new LeftDuel(opponent.Player, new DuelAt(duel, without)));
                }
            }

            throw new InvalidOperationException("Other calls changed a duel before every write that takes the player out of it.");
        }

        /// <summary>The duel over at the moment, withdrawn under the lock it was read with when it was still open; None when another call changed it first.</summary>
        private async Task<Option<Stored<DuelState>>> ClosedAsync(StoredDuel read, DateTimeOffset now)
        {
            DuelState closed = read.State.Value.WithdrawnAt(now);
            return closed.Progress.Stage == read.State.Value.Progress.Stage
                ? Option.Some(read.State)
                : await _store.TryWriteDuelAsync(read.Duel, read.State, closed, Option.None<SentRecord>());
        }

        /// <summary>
        /// The record of each opponent, from the player's results and from the duels left, brought in line with those duels and
        /// without the player. Throws when other calls changed one before every write, so that the player's own record stays
        /// and the next call goes on from it.
        /// </summary>
        private async Task ForgetAsync(DuelRecord record, IReadOnlyList<LeftDuel> left)
        {
            ILookup<string, DuelAt> duels = left.ToLookup(duel => duel.Opponent, duel => duel.Duel, StringComparer.Ordinal);
            List<string> opponents = record.OpponentsSince(DateTimeOffset.MinValue)
                .Concat(left.Select(duel => duel.Opponent))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            IReadOnlyList<RecordChange> forgotten = await CallBatches.RunAsync(
                opponents, opponent => _records.ForgetAsync(opponent, duels[opponent].ToList(), _player));
            if (forgotten.Any(change => !change.IsStored))
            {
                throw new InvalidOperationException("Other calls changed an opponent's duel record before every write that takes the player out of it.");
            }
        }

        /// <summary>A duel the player left, as it is without them, and the opponent still in it.</summary>
        private sealed record LeftDuel(string Opponent, DuelAt Duel);
    }
}
