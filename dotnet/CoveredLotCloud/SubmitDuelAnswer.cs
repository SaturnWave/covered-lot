using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// SubmitDuel's answer, written with the names <see cref="DuelAnswerJson"/> spells: the first result waits,
    /// <c>{"verdict":"waiting","waiting":{…}}</c>; the duel ended, <c>{"verdict":"ended","result":{…},"replay":"…"}</c>, with
    /// the first player's record when they sent one; or the record was refused, <c>{"verdict":"refused","refusal":"too-late"}</c>.
    /// </summary>
    public sealed class SubmitDuelAnswer
    {
        private SubmitDuelAnswer(string verdict, DuelWaitingAnswer? waiting, DuelResultAnswer? result, string? replay, string? refusal)
        {
            Verdict = verdict;
            Waiting = waiting;
            Result = result;
            Replay = replay;
            Refusal = refusal;
        }

        [JsonProperty(DuelAnswerJson.VerdictMember)]
        public string Verdict { get; }

        [JsonProperty(DuelAnswerJson.WaitingMember, NullValueHandling = NullValueHandling.Ignore)]
        public DuelWaitingAnswer? Waiting { get; }

        [JsonProperty(DuelAnswerJson.ResultMember, NullValueHandling = NullValueHandling.Ignore)]
        public DuelResultAnswer? Result { get; }

        [JsonProperty(DuelAnswerJson.ReplayMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Replay { get; }

        [JsonProperty(DuelAnswerJson.RefusalMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Refusal { get; }

        public static SubmitDuelAnswer Waited(DuelWaitingAnswer waiting) => new(DuelAnswerJson.WaitingVerdict, waiting, null, null, null);

        public static SubmitDuelAnswer Ended(DuelResultAnswer result, Option<string> replay) =>
            new(DuelAnswerJson.EndedVerdict, null, result, replay.TryGet(out string? record) ? record : null, null);

        public static SubmitDuelAnswer Refused(DuelRefusal reason) => new(DuelAnswerJson.RefusedVerdict, null, null, null, DuelAnswerJson.NameOf(reason));
    }
}
