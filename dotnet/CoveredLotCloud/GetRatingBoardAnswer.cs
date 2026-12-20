using System.Collections.Generic;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// GetRatingBoard's answer, written with the names <see cref="RatingBoardJson"/> spells:
    /// <c>{"rating":1840,"provisional":false,"standing":"below","top":[…],"around":[…]}</c>. The rating and its "?" are the
    /// player's own, as GetDuels answers them; the top is the board's, whether the player is on it or not; and "around" is
    /// there only when they stand below the top.
    /// </summary>
    public sealed class GetRatingBoardAnswer
    {
        private GetRatingBoardAnswer(
            int rating, bool isProvisional, string standing, IReadOnlyList<RatingRowAnswer> top, IReadOnlyList<RatingRowAnswer>? around)
        {
            Rating = rating;
            IsProvisional = isProvisional;
            Standing = standing;
            Top = top;
            Around = around;
        }

        /// <summary>The player's rating as the phone shows it, a whole number (Q194).</summary>
        [JsonProperty(DuelAnswerJson.RatingMember)]
        public int Rating { get; }

        [JsonProperty(DuelAnswerJson.ProvisionalMember)]
        public bool IsProvisional { get; }

        [JsonProperty(RatingBoardJson.StandingMember)]
        public string Standing { get; }

        /// <summary>The board's top, at most 100 rows from the highest rating down, each with its place.</summary>
        [JsonProperty(RatingBoardJson.TopMember)]
        public IReadOnlyList<RatingRowAnswer> Top { get; }

        /// <summary>At most 5 rows with a higher rating, the player's own, and at most 5 with the same rating or a lower one; left out unless they stand below the top.</summary>
        [JsonProperty(RatingBoardJson.AroundMember, NullValueHandling = NullValueHandling.Ignore)]
        public IReadOnlyList<RatingRowAnswer>? Around { get; }

        /// <summary>The player is in the top, which holds their row.</summary>
        public static GetRatingBoardAnswer InTop(int rating, bool isProvisional, IReadOnlyList<RatingRowAnswer> top) =>
            new(rating, isProvisional, RatingBoardJson.InTopStanding, top, null);

        /// <summary>The player is on the board, below its top.</summary>
        public static GetRatingBoardAnswer Below(
            int rating, bool isProvisional, IReadOnlyList<RatingRowAnswer> top, IReadOnlyList<RatingRowAnswer> around) =>
            new(rating, isProvisional, RatingBoardJson.BelowStanding, top, around);

        /// <summary>The player is not on the board: their rating is not settled.</summary>
        public static GetRatingBoardAnswer Unsettled(int rating, bool isProvisional, IReadOnlyList<RatingRowAnswer> top) =>
            new(rating, isProvisional, RatingBoardJson.UnsettledStanding, top, null);

        /// <summary>The player is not on the board: their last rated duel ended more than 7 days ago.</summary>
        public static GetRatingBoardAnswer Inactive(int rating, bool isProvisional, IReadOnlyList<RatingRowAnswer> top) =>
            new(rating, isProvisional, RatingBoardJson.InactiveStanding, top, null);
    }
}
