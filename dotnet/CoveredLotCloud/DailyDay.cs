using System;
using System.Globalization;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// A day of the Daily Lot: a calendar day in UTC. The daily rolls over at 00:00 UTC by the server's clock, never the
    /// phone's (E1). The day's key, <c>yyyy-MM-dd</c> in invariant digits, names its board in the hidden pool and the parts
    /// of its shared figures, and its month's key names the custom item those parts are kept in (<see cref="DailyBoard"/>,
    /// <see cref="FiguresParts"/>).
    /// </summary>
    public readonly struct DailyDay : IEquatable<DailyDay>, IComparable<DailyDay>
    {
        private const string KeyFormat = "yyyy-MM-dd";
        private const string MonthKeyFormat = "yyyy-MM";

        private readonly DateOnly _date;

        private DailyDay(DateOnly date) => _date = date;

        /// <summary>The day's key: <c>yyyy-MM-dd</c>, in invariant digits.</summary>
        public string Key => _date.ToString(KeyFormat, CultureInfo.InvariantCulture);

        /// <summary>The key of the day's month: <c>yyyy-MM</c>, in invariant digits.</summary>
        public string MonthKey => _date.ToString(MonthKeyFormat, CultureInfo.InvariantCulture);

        /// <summary>The UTC day the clock is in.</summary>
        public static DailyDay Today(TimeProvider clock)
        {
            ArgumentNullException.ThrowIfNull(clock);
            return Of(clock.GetUtcNow());
        }

        /// <summary>The UTC day the instant falls in.</summary>
        public static DailyDay Of(DateTimeOffset instant) => new(DateOnly.FromDateTime(instant.UtcDateTime));

        /// <summary>The day a key names. Only the key's own form reads: <c>yyyy-MM-dd</c> exactly, of a real date.</summary>
        public static Option<DailyDay> Parse(string key)
        {
            bool isDate = DateOnly.TryParseExact(key, KeyFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date);
            return isDate && new DailyDay(date).Key == key ? Option.Some(new DailyDay(date)) : Option.None<DailyDay>();
        }

        /// <summary>The Monday of the day's week: a league week runs Monday to Monday in UTC (Q184, <see cref="LeaguePeriod"/>).</summary>
        public DailyDay WeekStart => Plus(-DaysSinceMonday);

        /// <summary>The first day of the day's month.</summary>
        public DailyDay MonthStart => new(new DateOnly(_date.Year, _date.Month, 1));

        /// <summary>The first day of the month after the day's.</summary>
        public DailyDay NextMonthStart => new(new DateOnly(_date.Year, _date.Month, 1).AddMonths(1));

        /// <summary>The moment the day starts: 00:00 UTC.</summary>
        public DateTimeOffset Start => new(_date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        /// <summary>How many days the day comes after its week's Monday: 0 on a Monday, 6 on a Sunday.</summary>
        private int DaysSinceMonday => ((int)_date.DayOfWeek + 6) % 7;

        /// <summary>The day the given number of days after this one, or before it when the number is negative.</summary>
        public DailyDay Plus(int days) => new(_date.AddDays(days));

        /// <summary>How many days a later day comes after this one: 0 for this day itself. Throws for an earlier day.</summary>
        public int DaysUntil(DailyDay later) =>
            later >= this
                ? later._date.DayNumber - _date.DayNumber
                : throw new ArgumentOutOfRangeException(nameof(later), later.Key, "The day comes before this one.");

        public bool Equals(DailyDay other) => _date == other._date;

        public override bool Equals(object? obj) => obj is DailyDay other && Equals(other);

        public override int GetHashCode() => _date.GetHashCode();

        public int CompareTo(DailyDay other) => _date.CompareTo(other._date);

        public override string ToString() => Key;

        public static bool operator ==(DailyDay left, DailyDay right) => left.Equals(right);

        public static bool operator !=(DailyDay left, DailyDay right) => !left.Equals(right);

        public static bool operator <(DailyDay left, DailyDay right) => left.CompareTo(right) < 0;

        public static bool operator <=(DailyDay left, DailyDay right) => left.CompareTo(right) <= 0;

        public static bool operator >(DailyDay left, DailyDay right) => left.CompareTo(right) > 0;

        public static bool operator >=(DailyDay left, DailyDay right) => left.CompareTo(right) >= 0;
    }
}
