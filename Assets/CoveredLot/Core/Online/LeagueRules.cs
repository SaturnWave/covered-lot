using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Session;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The league's rules as the user decided them (docs/league-server.md): how many of its days a period counts (Q184,
    /// Q189) and the most points it can score, how many players a group is filled with (Q186, Q189), a period's points
    /// from its days' (Q184), the places of a group's points (Q187), and a place's band (Q186, Q189). The module ranks with
    /// them, and the phone shows what they gave.
    /// </summary>
    public static class LeagueRules
    {
        /// <summary>How many of its days a period counts: a week its best 5 (Q184), a month its best 20 (Q189).</summary>
        public static int DaysCounted(LeagueKind kind) => kind switch
        {
            LeagueKind.Weekly => 5,
            LeagueKind.Monthly => 20,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of league."),
        };

        /// <summary>The most points a period can score: 3, a win at par, on each day it counts, so 15 a week and 60 a month.</summary>
        public static LeaguePoints MostPoints(LeagueKind kind) => new((int)StarRating.Three * DaysCounted(kind));

        /// <summary>
        /// How many players a group is filled with (Q186, Q189): about 30 a week and about 100 a month. Players fill a period's
        /// groups in the order they join it, so a group holds this many, or a few more when calls of a rush meet at the first
        /// write of a part of the period's join count (<c>JoinParts</c> in the module).
        /// </summary>
        public static int GroupSize(LeagueKind kind) => kind switch
        {
            LeagueKind.Weekly => 30,
            LeagueKind.Monthly => 100,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of league."),
        };

        /// <summary>
        /// A period's points: its days' points added up, of its best <see cref="DaysCounted"/> days, so that a week scores at
        /// most 15 and a month at most 60. A period with fewer days adds up all of them.
        /// </summary>
        public static LeaguePoints TotalOf(LeagueKind kind, IEnumerable<LeaguePoints> days) =>
            new LeaguePoints(days.Select(day => day.Value).OrderByDescending(points => points).Take(DaysCounted(kind)).Sum());

        /// <summary>
        /// The place of each of a group's points, in their order: one more than how many points are above it. Equal points
        /// share a place, and the next place counts every player above it, as in sports: 15, 15 and 12 place 1, 1 and 3
        /// (Q187).
        /// </summary>
        public static IReadOnlyList<LeaguePlace> PlacesOf(IReadOnlyList<LeaguePoints> group) =>
            group.Select(points => new LeaguePlace(1 + group.Count(other => other.Value > points.Value))).ToList();

        /// <summary>The band of a place (Q186, Q189): 1st, 2nd, 3rd, 4th to 10th, 11th to 20th, or 21st and later.</summary>
        public static LeagueBand BandOf(LeaguePlace place) => place.Value switch
        {
            < 1 => throw new ArgumentOutOfRangeException(nameof(place), "A place counts from 1."),
            1 => LeagueBand.First,
            2 => LeagueBand.Second,
            3 => LeagueBand.Third,
            <= 10 => LeagueBand.FourthToTenth,
            <= 20 => LeagueBand.EleventhToTwentieth,
            _ => LeagueBand.TwentyFirstOn,
        };
    }
}
