using System;
using CoveredLot.Core.Accounts;

namespace CoveredLot.Online
{
    /// <summary>
    /// The game's servers for the player's account itself: the sign-in to it, and for the deletion of their data (Q115) the
    /// module's DeleteMyData and Unity's own deletion of the account. Each is for the account the phone has, and none is made for
    /// it (<see cref="InstallationPlayer.SignIn"/>, <see cref="InstallationPlayer.Delete"/>).
    /// </summary>
    public sealed class CloudAccount : IAccountServer
    {
        private readonly InstallationPlayer _player;

        public CloudAccount(InstallationPlayer player) => _player = player;

        public void SignIn() => _player.SignIn();

        public void DeleteData(Action<bool> answered) => _player.Delete((player, report) => player.DeleteMyData(report), answered);

        public void DeleteAccount(Action<bool> answered) => _player.Delete((player, report) => player.DeleteAccount(report), answered);
    }
}
