using System;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>A play in the duels' answers, <c>{"end":"won","peak":5,"par":4}</c>, or <c>{"end":"unsent"}</c> for an attempt not sent in time.</summary>
    public sealed class DuelPlayAnswer
    {
        private DuelPlayAnswer(string end, int? peak, int? par)
        {
            End = end;
            Peak = peak;
            Par = par;
        }

        [JsonProperty(DuelAnswerJson.EndMember)]
        public string End { get; }

        [JsonProperty(DuelAnswerJson.PeakMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Peak { get; }

        [JsonProperty(DuelAnswerJson.ParMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Par { get; }

        public static DuelPlayAnswer Of(DuelPlay play) => play switch
        {
            DuelPlay.Counted counted => new(DailyAnswerJson.NameOf(counted.Result.End), counted.Result.Peak.Bays.Value, counted.Result.Par.Bays.Value),
            DuelPlay.Unsent => new(DuelAnswerJson.UnsentEnd, null, null),
            _ => throw new ArgumentOutOfRangeException(nameof(play), play, "Not a play of a duel."),
        };
    }
}
