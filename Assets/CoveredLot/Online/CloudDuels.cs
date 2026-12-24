using System;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Online
{
    /// <summary>
    /// The duels' server as the game reaches it (docs/duel-server.md): the game's module on Unity Cloud, called as the
    /// installation's player, the one whose Daily Lots and league it counts (<see cref="InstallationPlayer"/>).
    /// </summary>
    public sealed class CloudDuels : IDuelServer
    {
        private readonly InstallationPlayer _player;

        public CloudDuels(InstallationPlayer player) => _player = player;

        public void StartDuel(Action<Option<DuelStartAnswer>> answered) =>
            _player.Ask<DuelStartAnswer>((player, report) => player.StartDuel(report), answered);

        public void CreateFriendDuel(Action<Option<DuelStartAnswer>> answered) =>
            _player.Ask<DuelStartAnswer>((player, report) => player.CreateFriendDuel(report), answered);

        public void JoinFriendDuel(FriendCode code, Action<Option<DuelJoinAnswer>> answered) =>
            _player.Ask<DuelJoinAnswer>((player, report) => player.JoinFriendDuel(code, report), answered);

        public void SubmitDuel(ActionRecord<Exit> record, Action<Option<DuelRecordAnswer>> answered) =>
            _player.Ask<DuelRecordAnswer>((player, report) => player.SubmitDuel(record, report), answered);

        public void GetDuels(Action<Option<DuelsAnswer>> answered) =>
            _player.Ask<DuelsAnswer>((player, report) => player.GetDuels(report), answered);

        public void GetDuel(DuelId duel, Action<Option<DuelReplaysAnswer>> answered) =>
            _player.Ask<DuelReplaysAnswer>((player, report) => player.GetDuel(duel, report), answered);

        public void BlockOpponent(DuelId duel, Action<Option<DuelBlockAnswer>> answered) =>
            _player.Ask<DuelBlockAnswer>((player, report) => player.BlockOpponent(duel, report), answered);

        public void SayLine(DuelId duel, DuelLine line, Action<Option<DuelSayAnswer>> answered) =>
            _player.Ask<DuelSayAnswer>((player, report) => player.SayLine(duel, line, report), answered);

        public void GetRatingBoard(Action<Option<RatingBoardAnswer>> answered) =>
            _player.Ask<RatingBoardAnswer>((player, report) => player.GetRatingBoard(report), answered);
    }
}
