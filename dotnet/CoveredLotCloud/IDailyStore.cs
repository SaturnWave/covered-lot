using System.Threading.Tasks;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// What the Daily Lot reads and writes for one player's call: a day's board in the pool, the day's shared figures, and
    /// the player's daily record. One seam, so that the tests can stand in for Unity's services; <see cref="CloudDailyStore"/>
    /// is the real one. A write replaces a value read before and carries the write lock it was read with: it answers false,
    /// changing nothing, when another call wrote the item after that read. A value read when nothing was stored has no
    /// lock, and its write is unconditional.
    /// </summary>
    public interface IDailyStore
    {
        /// <summary>The pool's board of the day; None when the pool has none.</summary>
        Task<Option<DailyBoard>> BoardAsync(DailyDay day);

        /// <summary>The day's figures. Throws when the day has none: the pool's tool writes them with the day's board.</summary>
        Task<Stored<DailyFigures>> FiguresAsync(DailyDay day);

        Task<bool> TryWriteFiguresAsync(DailyDay day, Stored<DailyFigures> read, DailyFigures changed);

        /// <summary>The player's daily record; <see cref="PlayerDaily.None"/>, with no lock, when the player has none.</summary>
        Task<Stored<PlayerDaily>> PlayerAsync();

        Task<bool> TryWritePlayerAsync(Stored<PlayerDaily> read, PlayerDaily changed);
    }
}
