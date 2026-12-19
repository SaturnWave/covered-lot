using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// BlockOpponent's answer, written with the names <see cref="DuelAnswerJson"/> spells: <c>{"state":"blocked"}</c>, or
    /// <c>{"state":"unknown"}</c> when none of the player's results is of that duel with an opponent.
    /// </summary>
    public sealed class BlockOpponentAnswer
    {
        private BlockOpponentAnswer(string state) => State = state;

        [JsonProperty(DuelAnswerJson.StateMember)]
        public string State { get; }

        public static BlockOpponentAnswer Blocked() => new(DuelAnswerJson.BlockedState);

        public static BlockOpponentAnswer Unknown() => new(DuelAnswerJson.UnknownState);
    }
}
