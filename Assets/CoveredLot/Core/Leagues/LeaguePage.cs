using System.Collections.Generic;
using CoveredLot.Core.Daily;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// A league period as its page shows it: the period, its days with what the player's Daily Lots came to, and how the
    /// player stands. The days are the phone's own, and the points in the table the server's.
    /// </summary>
    public sealed class LeaguePage
    {
        private LeaguePage(LeagueSpan span, UtcDay today, ReadOnlyArray<DailyRowDay> days, LeagueStanding standing)
        {
            Span = span;
            Today = today;
            Days = days;
            Standing = standing;
        }

        public LeagueSpan Span { get; }

        /// <summary>The day the page shows the period on, which is one of its days.</summary>
        public UtcDay Today { get; }

        /// <summary>The period's days, from its first.</summary>
        public ReadOnlyArray<DailyRowDay> Days { get; }

        public LeagueStanding Standing { get; }

        internal static LeaguePage Of(LeagueSpan span, UtcDay today, DailyDays days, LeagueStanding standing) =>
            new(span, today, DaysOf(span, today, days), standing);

        /// <summary>The period's days on the day, each with its mark in the player's days.</summary>
        internal static ReadOnlyArray<DailyRowDay> DaysOf(LeagueSpan span, UtcDay today, DailyDays days)
        {
            var row = new List<DailyRowDay>(span.Days);
            for (int index = 0; index < span.Days; index++)
            {
                row.Add(DailyRowDay.Of(span.DayAt(index), today, days));
            }

            return ReadOnlyArray.CopyOf(row);
        }
    }
}
