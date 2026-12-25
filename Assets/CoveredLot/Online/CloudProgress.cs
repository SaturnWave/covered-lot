using System;
using System.Globalization;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;

namespace CoveredLot.Online
{
    /// <summary>
    /// The server of the copy of the player's progress as the game reaches it (docs/play-games.md): the game's module on Unity
    /// Cloud, called as the installation's player, whose account is the one linked with their Google Play Games
    /// (<see cref="InstallationPlayer"/>).
    /// </summary>
    public sealed class CloudProgress : IProgressServer
    {
        private readonly InstallationPlayer _player;

        public CloudProgress(InstallationPlayer player) => _player = player;

        /// <summary>A name for a phone in the copy: made at random, and used for nothing else.</summary>
        public static PhoneId NewPhone() => PhoneId.Parse(Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)).TryGet(out PhoneId? phone)
            ? phone
            : throw new InvalidOperationException("A UUID's digits are no phone's name any more.");

        public void GetProgress(Action<Option<ProgressAnswer>> answered) => _player.Ask<ProgressAnswer>((player, report) => player.GetProgress(report), answered);

        public void KeepProgress(ProgressCopy copy, Action<Option<ProgressAnswer>> answered) =>
            _player.Ask<ProgressAnswer>((player, report) => player.KeepProgress(copy, report), answered);
    }
}
