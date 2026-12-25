using System;
using System.Globalization;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// The names of the league's Private custom items (docs/league-server.md), which only a server reaches: a period's join
    /// count, <c>test-league-week-2026-12-14</c> or <c>test-league-month-2026-12</c>, and its groups, the same name with
    /// "-g" and the group's number, <c>test-league-week-2026-12-14-g0003</c>. The players' module's begin with "live-"
    /// (<see cref="StoredNames"/>).
    /// </summary>
    public static class LeagueItems
    {
        public const string Start = StoredNames.Start + "league-";

        private const string GroupMark = "-g";

        /// <summary>The group's number in at least four digits, so that an item list shows a period's groups in order.</summary>
        private const string GroupNumberFormat = "D4";

        /// <summary>The item of the period's join count.</summary>
        public static string OfPeriod(LeaguePeriod period) => Start + KindWord(period.Kind) + "-" + period.Key;

        /// <summary>The item of the group's entries.</summary>
        public static string OfGroup(LeagueGroup group) =>
            OfPeriod(group.Period) + GroupMark + group.Number.ToString(GroupNumberFormat, CultureInfo.InvariantCulture);

        private static string KindWord(LeagueKind kind) => kind switch
        {
            LeagueKind.Weekly => "week",
            LeagueKind.Monthly => "month",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of league."),
        };
    }
}
