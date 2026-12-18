using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>A closed period's result in GetLeague's answer, <c>{"kind":"weekly","period":"2026-12-07","place":3,"size":30,"points":12,"band":"third"}</c>.</summary>
    public sealed class LeagueResultAnswer
    {
        private LeagueResultAnswer(string kind, string period, int place, int size, int points, string band)
        {
            Kind = kind;
            Period = period;
            Place = place;
            Size = size;
            Points = points;
            Band = band;
        }

        [JsonProperty(LeagueAnswerJson.KindMember)]
        public string Kind { get; }

        [JsonProperty(LeagueAnswerJson.PeriodMember)]
        public string Period { get; }

        [JsonProperty(LeagueAnswerJson.PlaceMember)]
        public int Place { get; }

        [JsonProperty(LeagueAnswerJson.SizeMember)]
        public int Size { get; }

        [JsonProperty(LeagueAnswerJson.PointsMember)]
        public int Points { get; }

        [JsonProperty(LeagueAnswerJson.BandMember)]
        public string Band { get; }

        public static LeagueResultAnswer Of(LeagueResult result) =>
            new(LeagueAnswerJson.NameOf(result.Kind), result.Period, result.Place.Value, result.Size, result.Points.Value, LeagueAnswerJson.NameOf(result.Band));
    }
}
