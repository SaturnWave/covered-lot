using System;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>The days of the week; each value is the day's place in the week, which begins on Monday, as the league's does (Q186).</summary>
    public enum Weekday
    {
        Monday = 1,
        Tuesday = 2,
        Wednesday = 3,
        Thursday = 4,
        Friday = 5,
        Saturday = 6,
        Sunday = 7,
    }

    /// <summary>The months of the year; each value is the month's number.</summary>
    public enum Month
    {
        January = 1,
        February = 2,
        March = 3,
        April = 4,
        May = 5,
        June = 6,
        July = 7,
        August = 8,
        September = 9,
        October = 10,
        November = 11,
        December = 12,
    }

    /// <summary>
    /// A UTC day as the Gregorian calendar writes it, which the Daily Lot's pages print. It is counted from the day's number,
    /// since Core's platform allowlist holds no date type.
    /// </summary>
    public readonly struct CalendarDate : IEquatable<CalendarDate>
    {
        private const int MonthsInYear = 12;

        private const int DaysInWeek = 7;

        /// <summary>The year day 0 begins.</summary>
        private const int FirstYear = 1970;

        /// <summary>Day 0, 1 January 1970, was a Thursday: three days after a Monday.</summary>
        private const int FirstDayAfterMonday = 3;

        private CalendarDate(int year, Month month, int dayOfMonth, Weekday weekday)
        {
            Year = year;
            Month = month;
            DayOfMonth = dayOfMonth;
            Weekday = weekday;
        }

        public int Year { get; }

        public Month Month { get; }

        /// <summary>The day of the month, from 1.</summary>
        public int DayOfMonth { get; }

        public Weekday Weekday { get; }

        /// <summary>The day's date: the whole years since 1970 and then the whole months are taken off its number, and what is left is the day of the month.</summary>
        public static CalendarDate Of(UtcDay day)
        {
            long left = day.Number;
            int year = FirstYear;
            while (left >= DaysIn(year))
            {
                left -= DaysIn(year);
                year++;
            }

            int month = 1;
            while (left >= DaysIn(year, month))
            {
                left -= DaysIn(year, month);
                month++;
            }

            var weekday = (Weekday)(((day.Number + FirstDayAfterMonday) % DaysInWeek) + 1);
            return new CalendarDate(year, (Month)month, (int)left + 1, weekday);
        }

        /// <summary>The UTC day of the date; None when the calendar has no such date, or it is before 1970, where no UTC day is counted.</summary>
        internal static Option<UtcDay> DayOf(int year, int month, int dayOfMonth)
        {
            if (year < FirstYear || !IsDate(year, month, dayOfMonth))
            {
                return Option.None<UtcDay>();
            }

            long days = dayOfMonth - 1;
            for (int before = FirstYear; before < year; before++)
            {
                days += DaysIn(before);
            }

            for (int before = 1; before < month; before++)
            {
                days += DaysIn(year, before);
            }

            return Option.Some(new UtcDay(days));
        }

        /// <summary>Whether the calendar has the date, of a year from 1 on.</summary>
        internal static bool IsDate(int year, int month, int dayOfMonth) =>
            year >= 1 && month >= 1 && month <= MonthsInYear && dayOfMonth >= 1 && dayOfMonth <= DaysIn(year, month);

        /// <summary>How many days the month of the year has.</summary>
        internal static int DaysIn(int year, Month month) => DaysIn(year, (int)month);

        public bool Equals(CalendarDate other) => Year == other.Year && Month == other.Month && DayOfMonth == other.DayOfMonth;

        public override bool Equals(object? obj) => obj is CalendarDate other && Equals(other);

        public override int GetHashCode() => (((Year * 16) + (int)Month) * 32) + DayOfMonth;

        public static bool operator ==(CalendarDate left, CalendarDate right) => left.Equals(right);

        public static bool operator !=(CalendarDate left, CalendarDate right) => !left.Equals(right);

        private static int DaysIn(int year) => IsLeapYear(year) ? 366 : 365;

        private static int DaysIn(int year, int month) => month switch
        {
            2 => IsLeapYear(year) ? 29 : 28,
            4 or 6 or 9 or 11 => 30,
            _ => 31,
        };

        private static bool IsLeapYear(int year) => year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);
    }
}
