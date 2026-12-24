using System;
using CoveredLot.Core.Accounts;

namespace CoveredLot.Online
{
    /// <summary>
    /// The game's servers for the deletion of the player's data (Q115): the module's DeleteMyData, and Unity's own deletion of
    /// the account. Both go out for the account the phone has, and none is made for them (<see cref="InstallationPlayer.Delete"/>).
    /// </summary>
    public sealed class CloudAccount : IAccountServer
    {
        private readonly InstallationPlayer _player;

        public CloudAccount(InstallationPlayer player) => _player = player;

        public void DeleteData(Action<bool> answered) => _player.Delete((player, report) => player.DeleteMyData(report), answered);

        public void DeleteAccount(Action<bool> answered) => _player.Delete((player, report) => player.DeleteAccount(report), answered);
    }
}
