using System.Collections.Generic;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>A row of a group's standings in GetLeague's answer, <c>{"name":[12,345],"points":12,"place":1,"you":true}</c>, "you" only on the player's own row.</summary>
    public sealed class LeagueRowAnswer
    {
        private LeagueRowAnswer(IReadOnlyList<int> name, int points, int place, bool? you)
        {
            Name = name;
            Points = points;
            Place = place;
            You = you;
        }

        /// <summary>The name's two numbers, first and second.</summary>
        [JsonProperty(LeagueAnswerJson.NameMember)]
        public IReadOnlyList<int> Name { get; }

        [JsonProperty(LeagueAnswerJson.PointsMember)]
        public int Points { get; }

        [JsonProperty(LeagueAnswerJson.PlaceMember)]
        public int Place { get; }

        /// <summary>True on the player's own row; left out of every other.</summary>
        [JsonProperty(LeagueAnswerJson.YouMember, NullValueHandling = NullValueHandling.Ignore)]
        public bool? You { get; }

        public static LeagueRowAnswer Of(LeagueEntry entry, LeaguePlace place, bool isYou) =>
            new(new[] { entry.Name.First, entry.Name.Second }, entry.Points.Value, place.Value, isYou ? true : null);
    }
}
