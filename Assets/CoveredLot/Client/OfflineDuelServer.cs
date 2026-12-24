using System;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Client
{
    /// <summary>
    /// A duel server that answers every call at once with no answer, as an offline phone's calls end, for the same games as
    /// <see cref="OfflineDailyServer"/>: the PlayMode tests' and the development bot's, which never reach Unity Cloud.
    /// </summary>
    internal sealed class OfflineDuelServer : IDuelServer
    {
        private OfflineDuelServer()
        {
        }

        public static OfflineDuelServer Instance { get; } = new();

        public void StartDuel(Action<Option<DuelStartAnswer>> answered) => answered(Option.None<DuelStartAnswer>());

        public void CreateFriendDuel(Action<Option<DuelStartAnswer>> answered) => answered(Option.None<DuelStartAnswer>());

        public void JoinFriendDuel(FriendCode code, Action<Option<DuelJoinAnswer>> answered) => answered(Option.None<DuelJoinAnswer>());

        public void SubmitDuel(ActionRecord<Exit> record, Action<Option<DuelRecordAnswer>> answered) => answered(Option.None<DuelRecordAnswer>());

        public void GetDuels(Action<Option<DuelsAnswer>> answered) => answered(Option.None<DuelsAnswer>());

        public void GetDuel(DuelId duel, Action<Option<DuelReplaysAnswer>> answered) => answered(Option.None<DuelReplaysAnswer>());

        public void BlockOpponent(DuelId duel, Action<Option<DuelBlockAnswer>> answered) => answered(Option.None<DuelBlockAnswer>());

        public void SayLine(DuelId duel, DuelLine line, Action<Option<DuelSayAnswer>> answered) => answered(Option.None<DuelSayAnswer>());

        public void GetRatingBoard(Action<Option<RatingBoardAnswer>> answered) => answered(Option.None<RatingBoardAnswer>());
    }
}
