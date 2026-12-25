using System;
using CoveredLot.Core.Accounts;

namespace CoveredLot.Client
{
    /// <summary>
    /// The servers of a phone that is offline, as the player's account meets them: nothing answers. For the same
    /// games as <see cref="OfflineDailyServer"/>: the PlayMode tests' and the development bot's, which never reach Unity Cloud.
    /// </summary>
    internal sealed class OfflineAccountServer : IAccountServer
    {
        private OfflineAccountServer()
        {
        }

        public static OfflineAccountServer Instance { get; } = new();

        public void SignIn()
        {
        }

        public void DeleteData(Action<bool> answered) => answered(false);

        public void DeleteAccount(Action<bool> answered) => answered(false);
    }
}
