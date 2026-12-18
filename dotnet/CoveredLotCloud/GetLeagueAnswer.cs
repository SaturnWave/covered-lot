using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// GetLeague's answer, written with the names <see cref="LeagueAnswerJson"/> spells for the module and the phone: the
    /// week's table, the month's only when the call asked for it, and the results not shown before, an empty array when
    /// there is none.
    /// </summary>
    public sealed class GetLeagueAnswer
    {
        private GetLeagueAnswer(LeagueTableAnswer week, LeagueTableAnswer? month, IReadOnlyList<LeagueResultAnswer> results)
        {
            Week = week;
            Month = month;
            Results = results;
        }

        [JsonProperty(LeagueAnswerJson.WeekMember)]
        public LeagueTableAnswer Week { get; }

        [JsonProperty(LeagueAnswerJson.MonthMember, NullValueHandling = NullValueHandling.Ignore)]
        public LeagueTableAnswer? Month { get; }

        [JsonProperty(LeagueAnswerJson.ResultsMember)]
        public IReadOnlyList<LeagueResultAnswer> Results { get; }

        public static GetLeagueAnswer Of(LeagueTableAnswer week, Option<LeagueTableAnswer> month, IEnumerable<LeagueResult> results) =>
            new(week, month.TryGet(out LeagueTableAnswer? asked) ? asked : null, results.Select(LeagueResultAnswer.Of).ToList());
    }
}
