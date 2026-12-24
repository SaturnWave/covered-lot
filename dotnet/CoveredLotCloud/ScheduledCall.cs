using System;
using Unity.Services.CloudCode.Core;

namespace CoveredLotCloud
{
    /// <summary>
    /// A call by one of the module's schedules: Unity's Scheduler fires the events of cloud/close-leagues.sched and
    /// cloud/delete-players.sched once an hour, and of cloud/clean-duels.sched four times, and the trigger of the same name in
    /// cloud/ calls the module with it as a service, with no player; the call reaches Cloud Save with its service token. A call
    /// that carries a player is not one. The rules cloud/players-cannot-close-leagues.ac, cloud/players-cannot-clean-duels.ac
    /// and cloud/players-cannot-delete-players.ac deny players the three functions, and this refuses such a call as well.
    /// </summary>
    public static class ScheduledCall
    {
        /// <summary>The call's context. Throws when a player made the call.</summary>
        public static IExecutionContext Of(IExecutionContext context) =>
            string.IsNullOrEmpty(context.PlayerId) ? context : throw new InvalidOperationException("Only the module's schedules can call this endpoint.");
    }
}
