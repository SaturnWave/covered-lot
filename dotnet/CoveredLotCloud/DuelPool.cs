using System;
using System.Threading.Tasks;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>A board a take moved out of the duels' pool, with the slot it was in.</summary>
    public sealed record TakenBoard(DuelSlot Slot, PoolBoard Board);

    /// <summary>
    /// Takes boards from the duels' pool for new duels (docs/duel-server.md section 1). A take writes one part of the
    /// pool's count one higher under its write lock, which hands that part's next slot to this take alone; then it reads
    /// the slot's board and deletes the slot under the lock it read it with, so the pool never holds a board a duel was
    /// given. A slot with no board left in it was taken already, by a take the count does not show (were the count ever
    /// written back), and the take passes it over for the next one.
    /// </summary>
    public sealed class DuelPool
    {
        /// <summary>The most writes of a part one take tries, as many as for the day's figures (Q185).</summary>
        public const int PartWriteAttempts = 10;

        /// <summary>The most slots with no board one take passes over: past these, the count and the slots disagree.</summary>
        public const int MostPassedOver = 3;

        private readonly IDuelPoolStore _store;
        private readonly IPartSpread _spread;
        private readonly TimeProvider _clock;

        public DuelPool(IDuelPoolStore store, IPartSpread spread, TimeProvider clock)
        {
            _store = store;
            _spread = spread;
            _clock = clock;
        }

        /// <summary>
        /// A board taken out of the pool for a new duel; None when the pool has no slot left. Throws
        /// <see cref="InvalidOperationException"/> when other takes wrote the parts first on every try, or when more slots
        /// than <see cref="MostPassedOver"/> had no board.
        /// </summary>
        public async Task<Option<TakenBoard>> TakeAsync()
        {
            for (int passedOver = 0; passedOver <= MostPassedOver; passedOver++)
            {
                if (!(await NextSlotAsync()).TryGet(out DuelSlot slot))
                {
                    return Option.None<TakenBoard>();
                }

                if ((await _store.SlotAsync(slot)).TryGet(out Stored<PoolBoard>? read) && await _store.TryDeleteSlotAsync(slot, read))
                {
                    return Option.Some(new TakenBoard(slot, read.Value));
                }
            }

            throw new InvalidOperationException("The duels' pool's count handed out more slots with no board than a take passes over.");
        }

        /// <summary>The next slot of a part that has one left, handed to this take by its write of the part; None when no part has one.</summary>
        private async Task<Option<DuelSlot>> NextSlotAsync()
        {
            PartNumber part = _spread.FirstPart();
            for (int pass = 1; pass <= PartWriteAttempts; pass++)
            {
                if (pass > 1)
                {
                    int conflicts = pass - 1;
                    await Task.Delay(_spread.PauseAfter(conflicts), _clock);
                    part = _spread.PartAfter(part);
                }

                if (!(await _store.CountAsync()).TryGet(out DuelPoolCount? count) || !count.FirstWithSlotLeft(part).TryGet(out PartNumber open))
                {
                    return Option.None<DuelSlot>();
                }

                Stored<DuelPoolPart> read = count[open];
                if (await _store.TryWritePartAsync(open, read, read.Value.WithOneMore()))
                {
                    return Option.Some(count.NextOf(open));
                }

                part = open;
            }

            throw new InvalidOperationException("Other takes wrote the parts of the duels' pool's count before every write.");
        }
    }
}
