using System.Collections.Generic;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// GetDuels' answer, written with the names <see cref="DuelAnswerJson"/> spells:
    /// <c>{"rating":1500,"provisional":true,"open":{…},"waiting":[…],"results":[…]}</c>, "open" only while the player has an
    /// open attempt.
    /// </summary>
    public sealed class GetDuelsAnswer
    {
        public GetDuelsAnswer(int rating, bool isProvisional, DuelAttemptAnswer? open, IReadOnlyList<DuelWaitingAnswer> waiting, IReadOnlyList<DuelResultAnswer> results)
        {
            Rating = rating;
            IsProvisional = isProvisional;
            Open = open;
            Waiting = waiting;
            Results = results;
        }

        /// <summary>The player's rating as the phone shows it, a whole number (Q194).</summary>
        [JsonProperty(DuelAnswerJson.RatingMember)]
        public int Rating { get; }

        [JsonProperty(DuelAnswerJson.ProvisionalMember)]
        public bool IsProvisional { get; }

        [JsonProperty(DuelAnswerJson.OpenMember, NullValueHandling = NullValueHandling.Ignore)]
        public DuelAttemptAnswer? Open { get; }

        /// <summary>The player's results that wait for their opponents', the oldest first.</summary>
        [JsonProperty(DuelAnswerJson.WaitingMember)]
        public IReadOnlyList<DuelWaitingAnswer> Waiting { get; }

        /// <summary>The player's last results, the newest first.</summary>
        [JsonProperty(DuelAnswerJson.ResultsMember)]
        public IReadOnlyList<DuelResultAnswer> Results { get; }
    }
}
