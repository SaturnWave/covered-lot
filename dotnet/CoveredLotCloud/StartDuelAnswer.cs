using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// StartDuel's answer, written with the names <see cref="DuelAnswerJson"/> spells: the attempt the player plays,
    /// <c>{"state":"playing","attempt":{…}}</c>; <c>{"state":"full"}</c> when 3 of their results wait and none of the others'
    /// fits them; or <c>{"state":"no-board"}</c> when none fits and the pool has no board left.
    /// </summary>
    public sealed class StartDuelAnswer
    {
        private StartDuelAnswer(string state, DuelAttemptAnswer? attempt)
        {
            State = state;
            Attempt = attempt;
        }

        [JsonProperty(DuelAnswerJson.StateMember)]
        public string State { get; }

        [JsonProperty(DuelAnswerJson.AttemptMember, NullValueHandling = NullValueHandling.Ignore)]
        public DuelAttemptAnswer? Attempt { get; }

        public static StartDuelAnswer Playing(DuelId duel, DuelSeat seat, PoolBoard board, DateTimeOffset due) =>
            new(DuelAnswerJson.PlayingState, DuelAttemptAnswer.Of(duel, seat, board, due));

        public static StartDuelAnswer Full() => new(DuelAnswerJson.FullState, null);

        public static StartDuelAnswer NoBoard() => new(DuelAnswerJson.NoBoardState, null);
    }
}
