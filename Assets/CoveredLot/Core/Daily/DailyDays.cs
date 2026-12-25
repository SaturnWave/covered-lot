using System;
using System.Linq;
using System.Text;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// The player's days with the Daily Lot (Q103): the mark of every UTC day from the first one played to the last. All
    /// the totals are counted from them when they are asked for, so a phone clock set wrong for a while spoils none: the marks
    /// name the days of the lots the server served. They grow by one mark a day.
    /// </summary>
    public sealed class DailyDays : IEquatable<DailyDays>
    {
        /// <summary>One missed day is forgiven in any so many days.</summary>
        private const int ForgivenOnceIn = 7;

        private const int DaysInWeek = 7;

        /// <summary>The first day played; day 0 while none is.</summary>
        private readonly UtcDay _first;

        /// <summary>The marks of the days from the first played to the last, neither of which is NotPlayed; empty while none is.</summary>
        private readonly DailyMark[] _marks;

        private DailyDays(UtcDay first, DailyMark[] marks)
        {
            _first = first;
            _marks = marks;
        }

        /// <summary>No day played: a new player's.</summary>
        public static DailyDays None { get; } = new(new UtcDay(0), Array.Empty<DailyMark>());

        /// <summary>Whether no try at any day's lot has ended yet.</summary>
        public bool IsEmpty => _marks.Length == 0;

        /// <summary>The first day played; None while none is.</summary>
        public Option<UtcDay> First => IsEmpty ? Option.None<UtcDay>() : Option.Some(_first);

        /// <summary>The last day played; None while none is.</summary>
        public Option<UtcDay> Last => IsEmpty ? Option.None<UtcDay>() : Option.Some(new UtcDay(_first.Number + _marks.Length - 1));

        /// <summary>How many of the days are solved, whatever day it is.</summary>
        internal int Solved => _marks.Count(DailyMarks.IsSolved);

        /// <summary>The marks as the kept text writes them: each day's digit, from the first day played.</summary>
        public string Digits
        {
            get
            {
                var digits = new StringBuilder(_marks.Length);
                foreach (DailyMark mark in _marks)
                {
                    digits.Append((char)('0' + (int)mark));
                }

                return digits.ToString();
            }
        }

        /// <summary>
        /// The days kept as the first day played and each day's digit from it (<see cref="Digits"/>); None unless every digit
        /// is a mark's and the first and the last are days played.
        /// </summary>
        public static Option<DailyDays> Kept(UtcDay first, string digits)
        {
            var marks = new DailyMark[digits.Length];
            for (int index = 0; index < digits.Length; index++)
            {
                int value = digits[index] - '0';
                if (value < (int)DailyMark.NotPlayed || value > (int)DailyMark.SolvedForThreePoints)
                {
                    return Option.None<DailyDays>();
                }

                marks[index] = (DailyMark)value;
            }

            bool endsArePlayed = marks.Length > 0 && marks[0] != DailyMark.NotPlayed && marks[marks.Length - 1] != DailyMark.NotPlayed;
            return endsArePlayed ? Option.Some(new DailyDays(first, marks)) : Option.None<DailyDays>();
        }

        /// <summary>The day's mark.</summary>
        public DailyMark Of(UtcDay day)
        {
            long index = day.Number - _first.Number;
            return index >= 0 && index < _marks.Length ? _marks[index] : DailyMark.NotPlayed;
        }

        /// <summary>These days with the day marked so, unless its mark is already that high: what a later try does never lowers a day.</summary>
        public DailyDays With(UtcDay day, DailyMark mark)
        {
            if (mark <= Of(day))
            {
                return this;
            }

            long first = IsEmpty ? day.Number : Math.Min(_first.Number, day.Number);
            long last = IsEmpty ? day.Number : Math.Max(_first.Number + _marks.Length - 1, day.Number);
            var marks = new DailyMark[last - first + 1];
            if (!IsEmpty)
            {
                Array.Copy(_marks, 0, marks, _first.Number - first, _marks.Length);
            }

            marks[day.Number - first] = mark;
            return new DailyDays(new UtcDay(first), marks);
        }

        /// <summary>The days of two phones together: of each day the higher mark.</summary>
        internal DailyDays JoinedWith(DailyDays other)
        {
            if (IsEmpty || other.IsEmpty)
            {
                return IsEmpty ? other : this;
            }

            long first = Math.Min(_first.Number, other._first.Number);
            long end = Math.Max(_first.Number + _marks.Length, other._first.Number + other._marks.Length);
            var marks = new DailyMark[end - first];
            for (int index = 0; index < marks.Length; index++)
            {
                var day = new UtcDay(first + index);
                marks[index] = Of(day) > other.Of(day) ? Of(day) : other.Of(day);
            }

            return new DailyDays(new UtcDay(first), marks);
        }

        /// <summary>
        /// The totals on the day (Q103). A run counts the days solved; it goes on over one missed day in any seven, which it
        /// does not count, and a second missed day within them ends it, so the next day solved starts a new one. The day asked
        /// about is not missed yet: its lot can still be solved.
        /// </summary>
        public DailyCounts CountsOn(UtcDay today)
        {
            int solved = 0;
            int onTheFirstTry = 0;
            int running = 0;
            int best = 0;
            Option<long> forgiven = Option.None<long>();
            for (long day = _first.Number; !IsEmpty && day <= today.Number; day++)
            {
                DailyMark mark = Of(new UtcDay(day));
                if (DailyMarks.IsSolved(mark))
                {
                    solved++;
                    onTheFirstTry += mark == DailyMark.SolvedLater ? 0 : 1;
                    running++;
                    best = Math.Max(best, running);
                }
                else if (day < today.Number)
                {
                    bool isForgiven = running > 0 && !(forgiven.TryGet(out long before) && day - before < ForgivenOnceIn);
                    running = isForgiven ? running : 0;
                    forgiven = isForgiven ? Option.Some(day) : Option.None<long>();
                }
            }

            return new DailyCounts(solved, onTheFirstTry, running, best);
        }

        /// <summary>
        /// The first of the seven days the page's row shows on the day: the player's first week from its first day on, then the
        /// seven days that end today. A player with no day yet starts today.
        /// </summary>
        public UtcDay RowStartOn(UtcDay today)
        {
            bool isFirstWeek = IsEmpty || today.Number - _first.Number < DaysInWeek;
            if (isFirstWeek)
            {
                return IsEmpty || _first > today ? today : _first;
            }

            return new UtcDay(today.Number - DaysInWeek + 1);
        }

        public bool Equals(DailyDays? other) => other is not null && _first == other._first && string.Equals(Digits, other.Digits, StringComparison.Ordinal);

        public override bool Equals(object? obj) => Equals(obj as DailyDays);

        public override int GetHashCode() => _first.GetHashCode() ^ (_marks.Length << 20);
    }
}
