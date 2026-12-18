using System.Collections.Generic;
using CoveredLot.Core.Online;
using Newtonsoft.Json;

namespace CoveredLotCloud
{
    /// <summary>
    /// A table of GetLeague's answer: <c>{"state":"not-started"}</c>, or the standings of the player's group,
    /// <c>{"state":"standings","period":"2026-12-14","days-left":3,"rows":[…]}</c>. Each case comes from its own factory and
    /// holds only its own members.
    /// </summary>
    public sealed class LeagueTableAnswer
    {
        private LeagueTableAnswer(string state, string? period, int? daysLeft, IReadOnlyList<LeagueRowAnswer>? rows)
        {
            State = state;
            Period = period;
            DaysLeft = daysLeft;
            Rows = rows;
        }

        [JsonProperty(LeagueAnswerJson.StateMember)]
        public string State { get; }

        [JsonProperty(LeagueAnswerJson.PeriodMember, NullValueHandling = NullValueHandling.Ignore)]
        public string? Period { get; }

        [JsonProperty(LeagueAnswerJson.DaysLeftMember, NullValueHandling = NullValueHandling.Ignore)]
        public int? DaysLeft { get; }

        [JsonProperty(LeagueAnswerJson.RowsMember, NullValueHandling = NullValueHandling.Ignore)]
        public IReadOnlyList<LeagueRowAnswer>? Rows { get; }

        public static LeagueTableAnswer NotStarted() => new(LeagueAnswerJson.NotStartedState, null, null, null);

        /// <summary>The standings of the period whose key is given, with its days left, today's included, and its rows in their order.</summary>
        public static LeagueTableAnswer Standings(string period, int daysLeft, IReadOnlyList<LeagueRowAnswer> rows) =>
            new(LeagueAnswerJson.StandingsState, period, daysLeft, rows);
    }
}
