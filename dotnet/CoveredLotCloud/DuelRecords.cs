using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>A duel with its state at a moment, every deadline passed by then applied (<see cref="DuelState.ReadAt"/>).</summary>
    public sealed record DuelAt(DuelId Duel, DuelState State);

    /// <summary>
    /// What a change of a player's duel record came to: the record as changed, with no lock when the player has none; and
    /// whether it is stored so, which it is not when other calls changed the record before every write.
    /// </summary>
    public sealed record RecordChange(Stored<DuelRecord> Record, bool IsStored);

    /// <summary>
    /// The players' duel records as a duel changes them (docs/duel-server.md section 3): both players' records follow its end,
    /// whoever's call stores it, an opponent's hears the line a player says to them (Q232), and it forgets a player who deleted
    /// their online data. Each is one write of one record under its lock, with the record read again after a write another call
    /// beat, so that several duels of one player go into one write. A change a record has already writes nothing, and no player
    /// without a record gets one.
    /// </summary>
    public sealed class DuelRecords
    {
        private readonly IDuelStore _store;

        public DuelRecords(IDuelStore store) => _store = store;

        /// <summary>The player's record brought in line with the duels, in the order of their ends, each end marked seen as given (<see cref="DuelRecord.Settling"/>).</summary>
        public Task<RecordChange> FollowAsync(string player, IReadOnlyCollection<DuelAt> duels, bool seen) =>
            ChangeAsync(player, record => InLine(record, player, duels, seen));

        /// <summary>
        /// The opponent's record brought in line with the duels, and then without the player, who deleted their online data
        /// (<see cref="DuelRecord.Forgetting"/>).
        /// </summary>
        public Task<RecordChange> ForgetAsync(string opponent, IReadOnlyCollection<DuelAt> duels, string player) =>
            ChangeAsync(opponent, record => InLine(record, opponent, duels, seen: false).Forgetting(player));

        /// <summary>
        /// The opponent's record brought in line with the duels, as the line may come before the duel's end has reached it, and then
        /// with the player's line to them after the duel (<see cref="DuelRecord.Hearing"/>).
        /// </summary>
        public Task<RecordChange> TellAsync(string opponent, IReadOnlyCollection<DuelAt> duels, DuelId duel, DuelLine line, string player) =>
            ChangeAsync(opponent, record => InLine(record, opponent, duels, seen: false).Hearing(duel, line, player));

        private static DuelRecord InLine(DuelRecord record, string player, IEnumerable<DuelAt> duels, bool seen) =>
            duels.OrderBy(duel => duel.State.Progress.ClosedAt.Or(DateTimeOffset.MaxValue)).Aggregate(
                record,
                (settled, duel) => duel.State.SeatOf(player).TryGet(out DuelSeat seat) ? settled.Settling(duel.Duel, duel.State, seat, seen) : settled);

        /// <summary>The player's record with the change made and written, unless the change gives the same record back.</summary>
        private async Task<RecordChange> ChangeAsync(string player, Func<DuelRecord, DuelRecord> change)
        {
            var last = new RecordChange(new Stored<DuelRecord>(DuelRecord.New, null), IsStored: false);
            for (int pass = 1; pass <= Duels.RecordWriteAttempts; pass++)
            {
                Stored<DuelRecord> read = await _store.RecordAsync(player);
                DuelRecord changed = change(read.Value);
                if (ReferenceEquals(changed, read.Value))
                {
                    return new RecordChange(read, IsStored: true);
                }

                if ((await _store.TryWriteRecordAsync(player, read, changed)).TryGet(out Stored<DuelRecord>? written))
                {
                    return new RecordChange(written, IsStored: true);
                }

                last = new RecordChange(read with { Value = changed }, IsStored: false);
            }

            return last;
        }
    }
}
