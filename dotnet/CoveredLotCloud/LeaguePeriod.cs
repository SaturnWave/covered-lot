using System;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A league period on the Daily Lot's days (Q184, Q189): a week, Monday to Monday in UTC, or a calendar month in UTC.
    /// A player's points in it come from their counted results of its days (<see cref="PlayerDaily.PointsIn"/>). Its places
    /// are final once no result of its days can arrive: a day's counted attempt is sent by the end of the next UTC day, so a
    /// week's places are final on the Tuesday after it at 00:00 UTC, and a month's on the 2nd of the next month.
    /// </summary>
    public sealed record LeaguePeriod
    {
        private LeaguePeriod(LeagueKind kind, DailyDay first, DailyDay next)
        {
            Kind = kind;
            First = first;
            Next = next;
        }

        public LeagueKind Kind { get; }

        /// <summary>Its first day: a Monday, or the first day of a month.</summary>
        public DailyDay First { get; }

        /// <summary>The day after its last: the first day of the next period of its kind.</summary>
        public DailyDay Next { get; }

        /// <summary>Its key, which names its groups: a week's Monday, <c>yyyy-MM-dd</c>, or a month, <c>yyyy-MM</c>.</summary>
        public string Key => Kind switch
        {
            LeagueKind.Weekly => First.Key,
            LeagueKind.Monthly => First.MonthKey,
            _ => throw new InvalidOperationException("The period is of no kind of league."),
        };

        /// <summary>The moment its places are final: the end of the day after its last day, in UTC.</summary>
        public DateTimeOffset FinalAt => Next.Plus(1).Start;

        /// <summary>The period of its kind just before this one. A method, as a record prints its properties: a property would print its own.</summary>
        public LeaguePeriod Previous() => Of(Kind, First.Plus(-1));

        /// <summary>The period of its kind just after this one; a method, as <see cref="Previous"/> is.</summary>
        public LeaguePeriod Following() => Of(Kind, Next);

        /// <summary>The period of the kind that the day falls in.</summary>
        public static LeaguePeriod Of(LeagueKind kind, DailyDay day) => kind switch
        {
            LeagueKind.Weekly => new LeaguePeriod(kind, day.WeekStart, day.WeekStart.Plus(7)),
            LeagueKind.Monthly => new LeaguePeriod(kind, day.MonthStart, day.NextMonthStart),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of league."),
        };

        public bool Contains(DailyDay day) => First <= day && day < Next;

        /// <summary>The period of the kind that a key names, exactly as <see cref="Key"/> writes it; None for any other text.</summary>
        public static Option<LeaguePeriod> Parse(LeagueKind kind, string key)
        {
            Option<DailyDay> first = kind switch
            {
                LeagueKind.Weekly => DailyDay.Parse(key),
                LeagueKind.Monthly => DailyDay.Parse(key + "-01"),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of league."),
            };
            return first.TryGet(out DailyDay day) && Of(kind, day).Key == key ? Option.Some(Of(kind, day)) : Option.None<LeaguePeriod>();
        }
    }
}
