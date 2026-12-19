using System.Threading.Tasks;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' pool in Cloud Save as a take reaches it (docs/duel-server.md section 1): the count's item and the slots'
    /// items (<see cref="DuelPoolItems"/>). <see cref="CloudDuelPoolStore"/> is the module's; the tests keep one in memory.
    /// </summary>
    public interface IDuelPoolStore
    {
        /// <summary>
        /// The pool's count, its parts and its slots made in one read; None when the pool tool has not made the pool yet,
        /// which it marks by writing the slots made last. Throws when the slots made are there without every part, which
        /// the tool writes first.
        /// </summary>
        Task<Option<DuelPoolCount>> CountAsync();

        /// <summary>Writes the part's changed value under the lock it was read with; false when another call wrote the part first.</summary>
        Task<bool> TryWritePartAsync(PartNumber part, Stored<DuelPoolPart> read, DuelPoolPart changed);

        /// <summary>The slot's board with its write lock; None when the slot holds none, because a take deleted it.</summary>
        Task<Option<Stored<PoolBoard>>> SlotAsync(DuelSlot slot);

        /// <summary>Deletes the slot under the lock its board was read with; false when the slot changed or went since.</summary>
        Task<bool> TryDeleteSlotAsync(DuelSlot slot, Stored<PoolBoard> read);
    }
}
