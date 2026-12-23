using System;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Online
{
    /// <summary>
    /// The league's server as the game reaches it (docs/league-server.md): the game's module on Unity Cloud, called as the
    /// installation's player, the one whose Daily Lots it counts (<see cref="InstallationPlayer"/>).
    /// </summary>
    public sealed class CloudLeague : ILeagueServer
    {
        private readonly InstallationPlayer _player;

        public CloudLeague(InstallationPlayer player) => _player = player;

        public void GetLeague(bool withMonth, Action<Option<LeagueAnswer>> answered) =>
            _player.Ask<LeagueAnswer>((player, report) => player.GetLeague(withMonth, report), answered);

        public void LeaveLeague(Action<bool> answered) => _player.Tell((player, report) => player.LeaveLeague(report), answered);

        public void ChooseSign(Option<PlayerSign> sign, Action<bool> answered) =>
            _player.Tell((player, report) => player.ChooseSign(sign, report), answered);
    }
}
