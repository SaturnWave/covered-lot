using System;
using Unity.Services.CloudCode.Core;

namespace CoveredLotCloud
{
    /// <summary>
    /// A call by the league's schedule: Unity's Scheduler fires the event of cloud/close-leagues.sched each hour, and the
    /// trigger in cloud/close-leagues.tr calls the module with it as a service, with no player; the call reaches Cloud Save
    /// with its service token. A call that carries a player is not one. The rule cloud/players-cannot-close-leagues.ac
    /// denies players the function, and this refuses such a call as well.
    /// </summary>
    public static class ScheduledCall
    {
        /// <summary>The call's context. Throws when a player made the call.</summary>
        public static IExecutionContext Of(IExecutionContext context) =>
            string.IsNullOrEmpty(context.PlayerId) ? context : throw new InvalidOperationException("Only the league's schedule can call this endpoint.");
    }
}
