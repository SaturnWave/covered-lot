using System;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// A league period on the phone's days (Q184, Q189): a week, Monday to Sunday, or a calendar month, both in UTC. The
    /// server names its tables and its results by the same periods (<see cref="Key"/>).
    /// </summary>
    public readonly struct LeagueSpan : IEquatable<LeagueSpan>
    {
        private const int DaysInWeek = 7;

        /// <summary>A month's key is its first day's without the day of the month: "2026-12" of "2026-12-01".</summary>
        private const int MonthKeyLength = 7;

        private LeagueSpan(LeagueKind kind, UtcDay first, int days)
        {
            Kind = kind;
            First = first;
            Days = days;
        }

        public LeagueKind Kind { get; }

        /// <summary>Its first day: a Monday, or the first of a month.</summary>
        public UtcDay First { get; }

        /// <summary>How many days it has: a week 7, a month its own number.</summary>
        public int Days { get; }

        /// <summary>The key the server names it by: a week's Monday, <c>yyyy-MM-dd</c>, or a month, <c>yyyy-MM</c>.</summary>
        public string Key => Kind == LeagueKind.Monthly ? DailyLevel.KeyOf(First).Substring(0, MonthKeyLength) : DailyLevel.KeyOf(First);

        /// <summary>The period of the kind that the day falls in.</summary>
        public static LeagueSpan Of(LeagueKind kind, UtcDay day)
        {
            CalendarDate date = CalendarDate.Of(day);
            return kind switch
            {
                LeagueKind.Weekly => Between(kind, day.Number - ((int)date.Weekday - (int)Weekday.Monday), DaysInWeek),
                LeagueKind.Monthly => Between(kind, day.Number - (date.DayOfMonth - 1), CalendarDate.DaysIn(date.Year, date.Month)),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a kind of league."),
            };
        }

        /// <summary>The period of the kind that the key names; None for a text that is no key of one.</summary>
        public static Option<LeagueSpan> Named(LeagueKind kind, string key)
        {
            string firstDay = kind == LeagueKind.Monthly ? key + "-01" : key;
            if (!DailyLevel.DayOf(firstDay).TryGet(out UtcDay first))
            {
                return Option.None<LeagueSpan>();
            }

            LeagueSpan span = Of(kind, first);
            return string.Equals(span.Key, key, StringComparison.Ordinal) ? Option.Some(span) : Option.None<LeagueSpan>();
        }

        /// <summary>Its day of this place, from 0 for the first.</summary>
        public UtcDay DayAt(int index) => new(First.Number + index);

        /// <summary>The day's place in it, from 1 for the first.</summary>
        public int NumberOf(UtcDay day) => (int)(day.Number - First.Number) + 1;

        /// <summary>Whether the other period is of the same kind and starts when this one ends.</summary>
        public bool IsJustBefore(LeagueSpan other) => Kind == other.Kind && First.Number + Days == other.First.Number;

        public bool Equals(LeagueSpan other) => Kind == other.Kind && First == other.First;

        public override bool Equals(object? obj) => obj is LeagueSpan other && Equals(other);

        public override int GetHashCode() => (First.GetHashCode() * 2) + (int)Kind;

        public static bool operator ==(LeagueSpan left, LeagueSpan right) => left.Equals(right);

        public static bool operator !=(LeagueSpan left, LeagueSpan right) => !left.Equals(right);

        /// <summary>Its key, as test messages and logs show it.</summary>
        public override string ToString() => Key;

        /// <summary>The period of the days from this one on. The week 1970 began in is cut to the days of 1970, as no UTC day is counted before it.</summary>
        private static LeagueSpan Between(LeagueKind kind, long firstDay, int days)
        {
            long first = Math.Max(0, firstDay);
            return new LeagueSpan(kind, new UtcDay(first), (int)(firstDay + days - first));
        }
    }
}
