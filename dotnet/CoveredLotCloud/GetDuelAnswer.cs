using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// GetDuel's answer, written with the names <see cref="DuelAnswerJson"/> spells: a duel of the player's that is over,
    /// with the board both seats had, on which a replay is played, and the records they sent,
    /// <c>{"state":"replays","text":"…","par":4,"mine":"…","theirs":"…"}</c>, a record absent when its seat sent none (and
    /// theirs unless the duel ended); or <c>{"state":"unknown"}</c> for any other duel.
    /// </summary>
    public sealed class GetDuelAnswer
    {
        private GetDuelAnswer(string state, string? text, int? par, string? mine, string? theirs)
        {
            State = state;
            Text = text;
            Par = par;
            Mine = mine;
            Theirs = theirs;
        }

        [JsonProperty(DuelAnswerJson.StateMember)]
        public string State { get; }

        [JsonProperty(DuelAnswerJson.TextMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Text { get; }

        [JsonProperty(DuelAnswerJson.ParMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Par { get; }

        [JsonProperty(DuelAnswerJson.MineMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Mine { get; }

        [JsonProperty(DuelAnswerJson.TheirsMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Theirs { get; }

        public static GetDuelAnswer Replays(PoolBoard board, Option<string> mine, Option<string> theirs) => new(
            DuelAnswerJson.ReplaysState,
            board.Text,
            board.Par.Bays.Value,
            mine.TryGet(out string? own) ? own : null,
            theirs.TryGet(out string? other) ? other : null);

        public static GetDuelAnswer Unknown() => new(DuelAnswerJson.UnknownState, null, null, null, null);
    }
}
