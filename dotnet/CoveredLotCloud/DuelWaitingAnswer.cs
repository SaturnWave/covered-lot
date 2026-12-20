using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A result that waits for its opponent's in the duels' answers, <c>{"duel":"…","kind":"friend","mine":{…},"since":"…","code":"7KQ4MXT9"}</c>,
    /// whose code is there only in a friend duel no friend has taken.
    /// </summary>
    public sealed class DuelWaitingAnswer
    {
        private DuelWaitingAnswer(string duel, string kind, DuelPlayAnswer mine, string since, string? code)
        {
            Duel = duel;
            Kind = kind;
            Mine = mine;
            Since = since;
            Code = code;
        }

        [JsonProperty(DuelAnswerJson.DuelMember)]
        public string Duel { get; }

        [JsonProperty(DuelAnswerJson.KindMember)]
        public string Kind { get; }

        [JsonProperty(DuelAnswerJson.MineMember)]
        public DuelPlayAnswer Mine { get; }

        [JsonProperty(DuelAnswerJson.SinceMember)]
        public string Since { get; }

        /// <summary>The code the player sends a friend, while no friend has taken the duel with it; left out otherwise.</summary>
        [JsonProperty(DuelAnswerJson.CodeMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Code { get; }

        /// <summary>
        /// The duel's first result, the player's, as it waits: for a second player's result or for the second player's
        /// attempt. Throws for a duel whose first result does not wait.
        /// </summary>
        public static DuelWaitingAnswer Of(DuelId duel, DuelState state) => state.Progress switch
        {
            DuelProgress.Waiting waiting => Of(duel, waiting, waiting.First, waiting.Since, state.Code),
            DuelProgress.SecondPlaying second => Of(duel, second, second.First, second.Since, Option.None<FriendCode>()),
            _ => throw new ArgumentException("The duel's first result does not wait.", nameof(state)),
        };

        private static DuelWaitingAnswer Of(DuelId duel, DuelProgress progress, DuelPlay mine, DateTimeOffset since, Option<FriendCode> code) =>
            new(duel.Hex, DuelAnswerJson.NameOf(progress.Kind), DuelPlayAnswer.Of(mine), DuelTimes.Text(since), code.TryGet(out FriendCode? shown) ? shown.Text : null);
    }
}
