using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Online
{
    /// <summary>
    /// The Daily Lot's server as the game reaches it (Q182): the game's module on Unity Cloud, called as the installation's
    /// player (<see cref="InstallationPlayer"/>), who signs in with the first call.
    /// </summary>
    public sealed class CloudDaily : IDailyServer
    {
        private readonly InstallationPlayer _player;

        public CloudDaily(InstallationPlayer player) => _player = player;

        public void GetDaily(Action<Option<DailyAnswer>> answered) =>
            _player.Ask<DailyAnswer>((player, report) => player.GetDaily(report), answered);

        public void LookAtDaily(Action<Option<DailyAnswer>> answered) =>
            _player.Ask<DailyAnswer>((player, report) => player.LookAtDaily(report), answered);

        public void SubmitDaily(ActionRecord<Exit> record, Action<Option<DailyRecordAnswer>> answered) =>
            _player.Ask<DailyRecordAnswer>((player, report) => player.SubmitDaily(record, report), answered);
    }
}
