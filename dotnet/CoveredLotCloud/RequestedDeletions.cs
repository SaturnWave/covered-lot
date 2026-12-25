using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CoveredLotCloud
{
    /// <summary>
    /// The open requests' deletions (<see cref="DeletionRequest"/>, docs/online-data.md), which Unity's Scheduler starts once an
    /// hour as a service call with no player (<see cref="ScheduledCall"/>). It deletes the data of each player whose request has
    /// fallen due, the longest due first, and then closes the request, so that a deletion that failed or was cut off is made
    /// again an hour later. It starts none after <see cref="Budget"/>, so that the one under way ends within Cloud Code's 15
    /// seconds a call; what is left is still open at the next run.
    /// </summary>
    public sealed class RequestedDeletions
    {
        /// <summary>The module function that the schedule's trigger calls.</summary>
        public const string FunctionName = "DeletePlayers";

        /// <summary>How long a run starts deletions for, so that the one under way still ends within Cloud Code's 15 seconds.</summary>
        public static readonly TimeSpan Budget = TimeSpan.FromSeconds(8);

        private readonly IDeletionRequests _requests;
        private readonly Func<string, Task> _deletePlayer;
        private readonly TimeProvider _clock;

        /// <param name="requests">The open requests.</param>
        /// <param name="deletePlayer">Deletes what the module keeps of the player with the id (<see cref="PlayerDeletion"/>).</param>
        /// <param name="clock">The server's clock.</param>
        public RequestedDeletions(IDeletionRequests requests, Func<string, Task> deletePlayer, TimeProvider clock)
        {
            _requests = requests;
            _deletePlayer = deletePlayer;
            _clock = clock;
        }

        public async Task RunAsync()
        {
            DateTimeOffset start = _clock.GetUtcNow();
            IReadOnlyList<DeletionRequest> open = await _requests.OpenAsync();
            foreach (DeletionRequest request in open.Where(request => request.DueAt <= start).OrderBy(request => request.DueAt))
            {
                if (_clock.GetUtcNow() - start >= Budget)
                {
                    return;
                }

                await _deletePlayer(request.Player);
                await _requests.CloseAsync(request.Player);
            }
        }
    }
}
