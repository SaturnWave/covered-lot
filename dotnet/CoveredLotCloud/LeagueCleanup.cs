using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// The league's hourly cleanup (docs/league-server.md section 3), which Unity's Scheduler starts as a service call with
    /// no player (<see cref="ScheduledCall"/>). It writes each coming period's join count at zero before the period starts,
    /// so that every write a player's call makes to it carries a write lock. Then, for each final period of the last
    /// <see cref="WeeksBack"/> weeks and <see cref="MonthsBack"/> months, oldest first, it closes the groups that no member
    /// came back to (<see cref="LeagueClose"/>), from the first group it has not closed yet, which its mark in the period's
    /// join item keeps (<see cref="CloseMark"/>), and deletes that item once every group has closed.
    /// It starts no close after <see cref="Budget"/>, so that the close under way ends within Cloud Code's 15 seconds a
    /// call; the next hour goes on from the mark. Unity's Triggers deliver an event at least once, and each step can run
    /// again, or twice at once: a mark that a slower run moves back only has groups that have closed looked at again.
    /// </summary>
    public sealed class LeagueCleanup
    {
        /// <summary>The module function that the schedule's trigger calls.</summary>
        public const string FunctionName = "CloseLeagues";

        /// <summary>How many weeks back from this one the cleanup looks for final periods.</summary>
        public const int WeeksBack = 6;

        /// <summary>How many months back from this one the cleanup looks for final periods.</summary>
        public const int MonthsBack = 3;

        /// <summary>How long a run starts closes for, so that the close under way still ends within Cloud Code's 15 seconds.</summary>
        public static readonly TimeSpan Budget = TimeSpan.FromSeconds(8);

        private readonly ILeagueStore _store;
        private readonly TimeProvider _clock;
        private readonly LeagueClose _close;

        public LeagueCleanup(ILeagueStore store, TimeProvider clock)
        {
            _store = store;
            _clock = clock;
            _close = new LeagueClose(store);
        }

        /// <summary>One run: the coming periods' join counts at zero, then the closes of the final periods' groups until the budget is spent.</summary>
        public async Task RunAsync()
        {
            DateTimeOffset start = _clock.GetUtcNow();
            DailyDay today = DailyDay.Of(start);
            foreach (LeagueKind kind in new[] { LeagueKind.Weekly, LeagueKind.Monthly })
            {
                await PrepareAsync(LeaguePeriod.Of(kind, today).Following());
            }

            foreach (LeaguePeriod period in FinalPeriods(today, start))
            {
                bool isDone = await CleanAsync(period, start);
                if (!isDone)
                {
                    return;
                }
            }
        }

        /// <summary>The final periods the cleanup looks at, weeks then months, each kind's oldest first.</summary>
        private static IEnumerable<LeaguePeriod> FinalPeriods(DailyDay today, DateTimeOffset now) =>
            PeriodsBack(LeaguePeriod.Of(LeagueKind.Weekly, today), WeeksBack)
                .Concat(PeriodsBack(LeaguePeriod.Of(LeagueKind.Monthly, today), MonthsBack))
                .Where(period => period.FinalAt <= now);

        /// <summary>The periods of the kind before this one, as many as given, oldest first.</summary>
        private static IEnumerable<LeaguePeriod> PeriodsBack(LeaguePeriod current, int count)
        {
            var periods = new List<LeaguePeriod>(count);
            LeaguePeriod period = current;
            for (int step = 0; step < count; step++)
            {
                period = period.Previous();
                periods.Insert(0, period);
            }

            return periods;
        }

        /// <summary>Writes each part of the coming period's join count that no call has written yet at zero, before any player can join the period.</summary>
        private async Task PrepareAsync(LeaguePeriod coming)
        {
            JoinParts parts = await _store.JoinPartsAsync(coming);
            foreach (PartNumber part in PartNumber.All.Where(part => parts[part].WriteLock is null))
            {
                _ = await _store.TryWriteJoinPartAsync(coming, part, parts[part], JoinPart.Zero);
            }
        }

        /// <summary>
        /// Closes the final period's groups from its mark on, moving the mark past each, and deletes the period's join item
        /// once they have all closed. True when the period is done; false when the budget ran out first.
        /// </summary>
        private async Task<bool> CleanAsync(LeaguePeriod period, DateTimeOffset start)
        {
            JoinParts parts = await _store.JoinPartsAsync(period);
            if (!parts.IsWritten)
            {
                return true;
            }

            int groups = parts.Total == 0 ? 0 : LeagueGroup.Of(period, parts.Total - 1).Number + 1;
            for (CloseMark mark = await _store.CloseMarkAsync(period); mark.Group < groups; mark = mark.Past())
            {
                if (_clock.GetUtcNow() - start >= Budget)
                {
                    return false;
                }

                await _close.CloseAsync(new LeagueGroup(period, mark.Group));
                await _store.WriteCloseMarkAsync(period, mark.Past());
            }

            await _store.DeleteJoinCountAsync(period);
            return true;
        }
    }
}
