using System.Threading.Tasks;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// What the Daily Lot reads and writes for one player's call: a day's board in the pool, the parts of the day's shared
    /// figures, and the player's daily record. One seam, so that the tests can stand in for Unity's services;
    /// <see cref="CloudDailyStore"/> is the real one. A write replaces a value read before and carries the write lock it was
    /// read with: it answers false, changing nothing, when another call wrote the value after that read. A value read when
    /// nothing was stored has no lock, and its write is unconditional.
    /// </summary>
    public interface IDailyStore
    {
        /// <summary>The pool's board of the day; None when the pool has none.</summary>
        Task<Option<DailyBoard>> BoardAsync(DailyDay day);

        /// <summary>
        /// The day's figures: every part, each with its write lock, in one read. Throws when the day lacks a part: the pool's
        /// tool writes them all with the day's board.
        /// </summary>
        Task<FiguresParts> FiguresAsync(DailyDay day);

        /// <summary>Writes one part of the day's figures, carrying the lock it was read with.</summary>
        Task<bool> TryWriteFiguresPartAsync(DailyDay day, FiguresPartNumber part, Stored<FiguresPart> read, FiguresPart changed);

        /// <summary>The player's daily record; <see cref="PlayerDaily.None"/>, with no lock, when the player has none.</summary>
        Task<Stored<PlayerDaily>> PlayerAsync();

        Task<bool> TryWritePlayerAsync(Stored<PlayerDaily> read, PlayerDaily changed);
    }
}
