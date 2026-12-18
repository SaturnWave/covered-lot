using System;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// A league group: a period's players who arrived in one run of the kind's group size (Q186, Q188, Q189), kept in one
    /// Private custom item with one key for each member (<see cref="LeagueItems.OfGroup"/>). Group 0 holds the period's
    /// first arrivals.
    /// </summary>
    public sealed record LeagueGroup
    {
        public LeagueGroup(LeaguePeriod period, int number)
        {
            if (number < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number), "A group's number counts from 0.");
            }

            Period = period;
            Number = number;
        }

        public LeaguePeriod Period { get; }

        public int Number { get; }

        /// <summary>The group of the period that the arrival number falls in: arrivals 0 to 29 make a week's group 0, 30 to 59 its group 1, and so on.</summary>
        public static LeagueGroup Of(LeaguePeriod period, int arrival) =>
            arrival >= 0
                ? new LeagueGroup(period, arrival / LeagueRules.GroupSize(period.Kind))
                : throw new ArgumentOutOfRangeException(nameof(arrival), "An arrival number counts from 0.");
    }
}
