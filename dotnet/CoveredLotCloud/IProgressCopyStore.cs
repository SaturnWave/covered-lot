using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The store of the copies of players' progress (docs/play-games.md), one of each player, beside the league record that
    /// holds their name. <see cref="CloudProgressCopyStore"/> is the module's; the tests use a stand-in.
    /// </summary>
    public interface IProgressCopyStore
    {
        /// <summary>The player's copy with its write lock, none of either before the first was kept, and their badge, in one read.</summary>
        Task<CopiedPlayer> PlayerAsync(string player);

        /// <summary>Keeps the copy under the lock the one before it was read with, unconditionally when there was none; false when another call wrote first.</summary>
        Task<bool> TryWriteAsync(string player, Stored<Option<ProgressCopy>> read, ProgressCopy changed);
    }

    /// <summary>A player as their linked phones ask for them: the copy of their progress, and the name and sign others know them by.</summary>
    public sealed record CopiedPlayer(Stored<Option<ProgressCopy>> Copy, Option<PlayerBadge> Badge);
}
