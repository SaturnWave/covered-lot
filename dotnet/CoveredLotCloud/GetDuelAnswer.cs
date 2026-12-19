using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// GetDuel's answer, written with the names <see cref="DuelAnswerJson"/> spells: a duel of the player's that is over,
    /// with the records its seats sent, <c>{"state":"replays","mine":"…","theirs":"…"}</c>, each absent when that seat sent
    /// none (and theirs unless the duel ended); or <c>{"state":"unknown"}</c> for any other duel.
    /// </summary>
    public sealed class GetDuelAnswer
    {
        private GetDuelAnswer(string state, string? mine, string? theirs)
        {
            State = state;
            Mine = mine;
            Theirs = theirs;
        }

        [JsonProperty(DuelAnswerJson.StateMember)]
        public string State { get; }

        [JsonProperty(DuelAnswerJson.MineMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Mine { get; }

        [JsonProperty(DuelAnswerJson.TheirsMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Theirs { get; }

        public static GetDuelAnswer Replays(Option<string> mine, Option<string> theirs) =>
            new(DuelAnswerJson.ReplaysState, mine.TryGet(out string? own) ? own : null, theirs.TryGet(out string? other) ? other : null);

        public static GetDuelAnswer Unknown() => new(DuelAnswerJson.UnknownState, null, null);
    }
}
