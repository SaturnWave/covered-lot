using System.Collections.Generic;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// A row of a group's standings in GetLeague's answer,
    /// <c>{"name":[12,345],"sign":"snail","tag":"third","points":12,"place":1,"you":true}</c>, "sign" and "tag" only for a member
    /// who has one, and "you" only on the player's own row.
    /// </summary>
    public sealed class LeagueRowAnswer
    {
        private LeagueRowAnswer(IReadOnlyList<int> name, string? sign, string? tag, int points, int place, bool? you)
        {
            Name = name;
            Sign = sign;
            Tag = tag;
            Points = points;
            Place = place;
            You = you;
        }

        /// <summary>The name's two numbers, first and second.</summary>
        [JsonProperty(LeagueAnswerJson.NameMember)]
        public IReadOnlyList<int> Name { get; }

        /// <summary>The sign beside the name; left out when the member stands none there.</summary>
        [JsonProperty(LeagueAnswerJson.SignMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Sign { get; }

        /// <summary>The band of the member's place in the period just before; left out when they had none.</summary>
        [JsonProperty(LeagueAnswerJson.TagMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Tag { get; }

        [JsonProperty(LeagueAnswerJson.PointsMember)]
        public int Points { get; }

        [JsonProperty(LeagueAnswerJson.PlaceMember)]
        public int Place { get; }

        /// <summary>True on the player's own row; left out of every other.</summary>
        [JsonProperty(LeagueAnswerJson.YouMember, NullValueHandling = NullValueHandling.Ignore)]
        public bool? You { get; }

        public static LeagueRowAnswer Of(LeagueEntry entry, LeaguePlace place, bool isYou) => new(
            new[] { entry.Badge.Name.First, entry.Badge.Name.Second },
            entry.Badge.Sign.TryGet(out PlayerSign sign) ? LeagueAnswerJson.NameOf(sign) : null,
            entry.Tag.TryGet(out LeagueBand band) ? LeagueAnswerJson.NameOf(band) : null,
            entry.Points.Value,
            place.Value,
            isYou ? true : null);
    }
}
