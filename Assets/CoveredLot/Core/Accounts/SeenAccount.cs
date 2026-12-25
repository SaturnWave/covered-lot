using CoveredLot.Core.Online;

namespace CoveredLot.Core.Accounts
{
    /// <summary>One of the accounts online that a player may have, as the servers show it: which one it is, and what is kept of the player in it.</summary>
    public sealed class SeenAccount
    {
        public SeenAccount(PlayerCode code, ProgressAnswer kept)
        {
            Code = code;
            Kept = kept;
        }

        public PlayerCode Code { get; }

        /// <summary>The copy of the player's progress, and the name that other players know them by there.</summary>
        public ProgressAnswer Kept { get; }
    }
}
