using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// StartDuel's and CreateFriendDuel's answer, written with the names <see cref="DuelAnswerJson"/> spells: the attempt the
    /// player plays, <c>{"state":"playing","attempt":{…}}</c>; <c>{"state":"full"}</c> when 3 of their results wait; or
    /// <c>{"state":"no-board"}</c> when the pool has no board left. StartDuel answers either only when no waiting result fits.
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

        public static StartDuelAnswer Playing(DuelAttemptAnswer attempt) => new(DuelAnswerJson.PlayingState, attempt);

        public static StartDuelAnswer Full() => new(DuelAnswerJson.FullState, null);

        public static StartDuelAnswer NoBoard() => new(DuelAnswerJson.NoBoardState, null);
    }
}
