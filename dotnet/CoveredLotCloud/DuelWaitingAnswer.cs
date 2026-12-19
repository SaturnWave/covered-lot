using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>A result that waits for its opponent's in the duels' answers, <c>{"duel":"…","mine":{…},"since":"…"}</c>.</summary>
    public sealed class DuelWaitingAnswer
    {
        private DuelWaitingAnswer(string duel, DuelPlayAnswer mine, string since)
        {
            Duel = duel;
            Mine = mine;
            Since = since;
        }

        [JsonProperty(DuelAnswerJson.DuelMember)]
        public string Duel { get; }

        [JsonProperty(DuelAnswerJson.MineMember)]
        public DuelPlayAnswer Mine { get; }

        [JsonProperty(DuelAnswerJson.SinceMember)]
        public string Since { get; }

        /// <summary>
        /// The duel's first result, the player's, as it waits: for a second player's result or for the second player's
        /// attempt. Throws for a duel whose first result does not wait.
        /// </summary>
        public static DuelWaitingAnswer Of(DuelId duel, DuelState state) => state.Progress switch
        {
            DuelProgress.Waiting waiting => new(duel.Hex, DuelPlayAnswer.Of(waiting.First), DuelTimes.Text(waiting.Since)),
            DuelProgress.SecondPlaying second => new(duel.Hex, DuelPlayAnswer.Of(second.First), DuelTimes.Text(second.Since)),
            _ => throw new ArgumentException("The duel's first result does not wait.", nameof(state)),
        };
    }
}
