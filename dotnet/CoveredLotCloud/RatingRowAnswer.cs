using System.Collections.Generic;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A row of the rating board in GetRatingBoard's answer, <c>{"name":[12,345],"sign":"snail","rating":1840,"place":7,"you":true}</c>,
    /// "sign" only for a player who stands one beside their name, "place" only when the board's top has the row's rating, and
    /// "you" only on the player's own row.
    /// </summary>
    public sealed class RatingRowAnswer
    {
        private RatingRowAnswer(IReadOnlyList<int> name, string? sign, int rating, int? place, bool? you)
        {
            Name = name;
            Sign = sign;
            Rating = rating;
            Place = place;
            You = you;
        }

        /// <summary>The name's two numbers, first and second.</summary>
        [JsonProperty(LeagueAnswerJson.NameMember)]
        public IReadOnlyList<int> Name { get; }

        /// <summary>The sign beside the name; left out when the player stands none there.</summary>
        [JsonProperty(LeagueAnswerJson.SignMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Sign { get; }

        /// <summary>The rating as the phone shows it, a whole number (Q194).</summary>
        [JsonProperty(DuelAnswerJson.RatingMember)]
        public int Rating { get; }

        /// <summary>The place the row's rating has in the board's top; left out below it.</summary>
        [JsonProperty(LeagueAnswerJson.PlaceMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? Place { get; }

        /// <summary>True on the player's own row; left out of every other.</summary>
        [JsonProperty(LeagueAnswerJson.YouMember, NullValueHandling = NullValueHandling.Ignore)]
        public bool? You { get; }

        public static RatingRowAnswer Of(BoardRow row, Option<LeaguePlace> place, bool isYou) => new(
            new[] { row.Badge.Name.First, row.Badge.Name.Second },
            row.Badge.Sign.TryGet(out PlayerSign sign) ? LeagueAnswerJson.NameOf(sign) : null,
            row.Rating,
            place.TryGet(out LeaguePlace known) ? known.Value : null,
            isYou ? true : null);
    }
}
