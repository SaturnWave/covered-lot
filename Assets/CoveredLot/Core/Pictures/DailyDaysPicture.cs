using System;
using System.Collections.Generic;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>The hole of a day in the page's row of seven. Closed set.</summary>
    public enum DayHole
    {
        /// <summary>A past day whose lot the player did not solve: the paper is whole.</summary>
        None,

        /// <summary>Today before its lot is solved, or a day to come: a dashed ring where the hole will be.</summary>
        Ring,

        /// <summary>A day solved: the hole is punched.</summary>
        Punched,
    }

    /// <summary>A day in the page's row of seven: its name, its hole, and the league points its first try earned.</summary>
    public sealed class DailyDayPicture
    {
        internal DailyDayPicture(DailyRowDay day, bool hasTried)
        {
            Name = Copy.ShortNameOf(CalendarDate.Of(day.Day).Weekday);
            IsToday = day.Place == RowDayPlace.Today;
            bool isSolved = DailyMarks.IsSolved(day.Mark);
            Hole = isSolved ? DayHole.Punched : day.Place == RowDayPlace.Past ? DayHole.None : DayHole.Ring;
            Points = (isSolved || (IsToday && hasTried)) && DailyMarks.PointsOf(day.Mark).TryGet(out LeaguePoints points)
                ? Option.Some(Copy.DailyNumber(points.Value))
                : Option.None<string>();
        }

        /// <summary>"THU"</summary>
        public string Name { get; }

        /// <summary>Whether it is the page's own day, whose name is red.</summary>
        public bool IsToday { get; }

        public DayHole Hole { get; }

        /// <summary>The league points under the hole, none included: "3"; None while the day has none to show.</summary>
        public Option<string> Points { get; }
    }

    /// <summary>The player's days with the Daily Lot, at the ticket's foot: the row of seven, the totals, and the next reward. A closed set.</summary>
    public abstract class DailyDaysPicture
    {
        private DailyDaysPicture()
        {
        }

        /// <summary>The player's first day, before its first try has ended: seven holes to punch and the first reward.</summary>
        public sealed class FirstDay : DailyDaysPicture
        {
            internal FirstDay(DailyPage page)
            {
                Row = RowOf(page);
                Solved = Copy.DailyNumber(page.Counts.Solved);
                SolvedWords = Copy.DaysSolvedLines(page.Counts.Solved);
                Reward = RewardLine.After(page.Counts.Solved);
            }

            public ReadOnlyArray<DailyDayPicture> Row { get; }

            /// <summary>"0", before <see cref="SolvedWords"/>.</summary>
            public string Solved { get; }

            /// <summary>"DAYS" over "SOLVED".</summary>
            public ReadOnlyArray<string> SolvedWords { get; }

            /// <summary>The first reward; None when none is left.</summary>
            public Option<RewardLine> Reward { get; }
        }

        /// <summary>The player's days: the row, the days solved, the running count and the longest run, and the reward.</summary>
        public sealed class Running : DailyDaysPicture
        {
            internal Running(DailyPage page)
            {
                Row = RowOf(page);
                Solved = Copy.DailyNumber(page.Counts.Solved);
                SolvedWords = Copy.DaysSolvedLines(page.Counts.Solved);
                InARow = Copy.DailyNumber(page.Counts.Running);
                Best = Copy.DailyNumber(page.Counts.Best);
                Reward = RewardOn(page);
            }

            public ReadOnlyArray<DailyDayPicture> Row { get; }

            /// <summary>"23", before <see cref="SolvedWords"/>.</summary>
            public string Solved { get; }

            /// <summary>"DAYS" over "SOLVED".</summary>
            public ReadOnlyArray<string> SolvedWords { get; }

            /// <summary>"6", before <see cref="InARowWords"/>.</summary>
            public string InARow { get; }

            /// <summary>"IN A" over "ROW".</summary>
            public ReadOnlyArray<string> InARowWords { get; } = ReadOnlyArray.Of(Copy.DailyInARowTop, Copy.DailyInARowBottom);

            /// <summary>"11", after <see cref="BestWord"/>.</summary>
            public string Best { get; }

            public string BestWord { get; } = Copy.DailyBest;

            /// <summary>
            /// The next reward, before the day's first try has ended; after it, the reward this day's solve has paid. None
            /// when the day paid none, and past the last reward.
            /// </summary>
            public Option<RewardLine> Reward { get; }
        }

        /// <summary>The totals alone, for a player who has turned their streak off (Q103): what only ever grows, and the reward.</summary>
        public sealed class Totals : DailyDaysPicture
        {
            internal Totals(DailyPage page)
            {
                Solved = Copy.DailyNumber(page.Counts.Solved);
                SolvedWord = Copy.InOneLine(Copy.DaysSolvedLines(page.Counts.Solved));
                Best = Copy.DailyNumber(page.Counts.Best);
                Reward = RewardOn(page);
            }

            /// <summary>"23", over <see cref="SolvedWord"/>.</summary>
            public string Solved { get; }

            /// <summary>"DAYS SOLVED"</summary>
            public string SolvedWord { get; }

            /// <summary>"11", over <see cref="BestWord"/>.</summary>
            public string Best { get; }

            public string BestWord { get; } = Copy.DailyBestStreak;

            /// <summary>The reward the page shows with the streak too (<see cref="Running.Reward"/>).</summary>
            public Option<RewardLine> Reward { get; }
        }

        internal static DailyDaysPicture Of(DailyPage page) =>
            page.Streak == StreakSwitch.Off ? new Totals(page) : page.IsFirstLot ? new FirstDay(page) : new Running(page);

        /// <summary>The next reward until the day's first try has ended, and from then on the one this day's solve has paid.</summary>
        private static Option<RewardLine> RewardOn(DailyPage page) =>
            !(page.Standing is DailyStanding.Played) ? RewardLine.After(page.Counts.Solved)
            : DailyMarks.IsSolved(page.Mark) ? RewardLine.PaidAt(page.Counts.Solved)
            : Option.None<RewardLine>();

        private static ReadOnlyArray<DailyDayPicture> RowOf(DailyPage page)
        {
            bool hasTried = page.Standing is DailyStanding.Played;
            var row = new List<DailyDayPicture>(page.Row.Count);
            foreach (DailyRowDay day in page.Row)
            {
                row.Add(new DailyDayPicture(day, hasTried));
            }

            return ReadOnlyArray.CopyOf(row);
        }
    }

    /// <summary>
    /// What a total of days solved pays, in two parts of one line, the second kept whole: "At 30 days:" "300 gold." for the
    /// next reward, "30 days:" "+300 gold." for the one the day has just paid.
    /// </summary>
    public sealed class RewardLine
    {
        private RewardLine(string days, string gold)
        {
            Days = days;
            Gold = gold;
        }

        public string Days { get; }

        public string Gold { get; }

        /// <summary>The next reward after this total; None past the last.</summary>
        internal static Option<RewardLine> After(int daysSolved) =>
            DailyReward.After(daysSolved).TryGet(out DailyReward? next)
                ? Option.Some(new RewardLine(Copy.RewardDays(next), Copy.RewardGold(next)))
                : Option.None<RewardLine>();

        /// <summary>The reward this very total has paid; None for a total without one.</summary>
        internal static Option<RewardLine> PaidAt(int daysSolved) =>
            DailyReward.At(daysSolved).TryGet(out DailyReward? paid)
                ? Option.Some(new RewardLine(Copy.RewardReached(paid), Copy.RewardPaid(paid)))
                : Option.None<RewardLine>();
    }
}
