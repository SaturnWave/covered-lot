using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// SayLine's answer, written with the names <see cref="DuelAnswerJson"/> spells: <c>{"state":"said","line":"good-duel"}</c>
    /// with the line that stands, or <c>{"state":"unknown"}</c> when the player has no opponent in that duel to say one to.
    /// </summary>
    public sealed class SayLineAnswer
    {
        private SayLineAnswer(string state, string? line)
        {
            State = state;
            Line = line;
        }

        [JsonProperty(DuelAnswerJson.StateMember)]
        public string State { get; }

        [JsonProperty(DuelAnswerJson.LineMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Line { get; }

        public static SayLineAnswer Said(DuelLine line) => new(DuelAnswerJson.SaidState, DuelAnswerJson.NameOf(line));

        public static SayLineAnswer Unknown() => new(DuelAnswerJson.UnknownState, null);
    }
}
