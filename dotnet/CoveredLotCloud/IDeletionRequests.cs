using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoveredLotCloud
{
    /// <summary>
    /// The open requests that players' online data be deleted (<see cref="DeletionRequest"/>). <see cref="CloudDeletionRequests"/>
    /// is the module's; the tests use a stand-in.
    /// </summary>
    public interface IDeletionRequests
    {
        /// <summary>Leaves the request with both of the game's modules, in the place of the player's earlier one if that is still open.</summary>
        Task AskAsync(DeletionRequest request);

        /// <summary>The first page of this module's open requests, 20 at most: the others come up once these are closed.</summary>
        Task<IReadOnlyList<DeletionRequest>> OpenAsync();

        /// <summary>Closes the player's request with this module, which leaves nothing of it; done as well when it is closed already.</summary>
        Task CloseAsync(string player);
    }
}
