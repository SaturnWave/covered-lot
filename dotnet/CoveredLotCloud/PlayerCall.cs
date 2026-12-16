using System;
using Unity.Services.CloudCode.Core;

namespace CoveredLotCloud
{
    /// <summary>
    /// A call by a signed-in player: its context and the player's id, which Cloud Code takes from the caller's own token. A
    /// call with no player, such as one made with a service account, is not one, and the module's endpoints refuse it.
    /// </summary>
    public sealed class PlayerCall
    {
        private PlayerCall(IExecutionContext context, string playerId)
        {
            Context = context;
            PlayerId = playerId;
        }

        public IExecutionContext Context { get; }

        public string PlayerId { get; }

        /// <summary>The call's player. Throws when no player made the call.</summary>
        public static PlayerCall Of(IExecutionContext context) =>
            new(context, context.PlayerId ?? throw new InvalidOperationException("Only a signed-in player can call this endpoint."));
    }
}
