using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// JoinFriendDuel's answer, written with the names <see cref="DuelAnswerJson"/> spells: the friend's duel, which the player
    /// plays second, <c>{"state":"playing","attempt":{…}}</c>; or the first check the code failed,
    /// <c>{"state":"refused","refusal":"taken"}</c>.
    /// </summary>
    public sealed class JoinFriendDuelAnswer
    {
        private JoinFriendDuelAnswer(string state, DuelAttemptAnswer? attempt, string? refusal)
        {
            State = state;
            Attempt = attempt;
            Refusal = refusal;
        }

        [JsonProperty(DuelAnswerJson.StateMember)]
        public string State { get; }

        [JsonProperty(DuelAnswerJson.AttemptMember, NullValueHandling = NullValueHandling.Ignore)]
        public DuelAttemptAnswer? Attempt { get; }

        [JsonProperty(DuelAnswerJson.RefusalMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Refusal { get; }

        public static JoinFriendDuelAnswer Playing(DuelAttemptAnswer attempt) => new(DuelAnswerJson.PlayingState, attempt, null);

        public static JoinFriendDuelAnswer Refused(DuelJoinRefusal reason) => new(DuelAnswerJson.RefusedState, null, DuelAnswerJson.NameOf(reason));
    }
}
