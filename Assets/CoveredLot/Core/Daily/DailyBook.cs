using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// What the phone keeps of the player's Daily Lot: the first try at the newest lot served and the later one that did
    /// better, an earlier day's first that still waits for the server, the days played, whether the player has been on the
    /// page, which takes the NEW off its ticket, and whether they see their streak. Immutable; the desk turns it over
    /// (<see cref="DailyDesk"/>), and <see cref="DailyBookJson"/> writes it.
    /// </summary>
    public sealed class DailyBook
    {
        internal DailyBook(
            bool pageSeen, StreakSwitch streak, DailyDays days, Option<DailyTry> newest, Option<DailyResult> bestLater, Option<DailyTry.Ended> unsent)
        {
            PageSeen = pageSeen;
            Streak = streak;
            Days = days;
            Newest = newest;
            BestLater = bestLater;
            Unsent = unsent;
        }

        /// <summary>A player's before their first visit.</summary>
        public static DailyBook Empty { get; } =
            new(pageSeen: false, StreakSwitch.On, DailyDays.None, Option.None<DailyTry>(), Option.None<DailyResult>(), Option.None<DailyTry.Ended>());

        /// <summary>Whether the player has been on the Daily Lot's page.</summary>
        public bool PageSeen { get; }

        /// <summary>Whether the page shows the player's days in a row: on, until they turn it off.</summary>
        public StreakSwitch Streak { get; }

        public DailyDays Days { get; }

        /// <summary>The first try at the newest lot the server has served; None before the first.</summary>
        public Option<DailyTry> Newest { get; }

        /// <summary>The best later try at that lot, once one has solved it with more stars than the first try earned; None before.</summary>
        public Option<DailyResult> BestLater { get; }

        /// <summary>
        /// An earlier day's first try whose record still waits for the server, which takes it until the end of the day after
        /// its own; None when none waits.
        /// </summary>
        public Option<DailyTry.Ended> Unsent { get; }

        internal DailyBook WithPageSeen() => new(pageSeen: true, Streak, Days, Newest, BestLater, Unsent);

        internal DailyBook WithStreak(StreakSwitch streak) => new(PageSeen, streak, Days, Newest, BestLater, Unsent);

        internal DailyBook WithDays(DailyDays days) => new(PageSeen, Streak, days, Newest, BestLater, Unsent);

        /// <summary>
        /// This book with the try as the newest. One of an earlier day before it goes, and the later tries at its lot with it:
        /// an open one is over with its day, and one that waits for the server waits on as <see cref="Unsent"/>. A later try
        /// at the same lot stays while it is still the better one: the server may have counted a first try on another phone.
        /// </summary>
        internal DailyBook WithTry(DailyTry next)
        {
            if (HoldsTheLotOf(next.Day))
            {
                bool isStillBetter = BestLater.TryGet(out DailyResult? later) && next.Ending.TryGet(out DailyResult? first) && later.HasMoreStarsThan(first);
                return new(PageSeen, Streak, Days, Option.Some(next), isStillBetter ? BestLater : Option.None<DailyResult>(), Unsent);
            }

            Option<DailyTry.Ended> unsent = Newest.TryGet(out DailyTry? before) && before is DailyTry.Ended ended ? Option.Some(ended) : Unsent;
            return new(PageSeen, Streak, Days, Option.Some(next), Option.None<DailyResult>(), unsent);
        }

        /// <summary>
        /// This book once a later try at the day's lot has ended so: it holds the try when it earned more stars than every one
        /// before it, and stays as it is otherwise, as it does when the day's lot is the newest no more.
        /// </summary>
        internal DailyBook WithLater(UtcDay day, DailyResult later) =>
            HoldsTheLotOf(day) && Best.TryGet(out DailyResult? best) && later.HasMoreStarsThan(best)
                ? new(PageSeen, Streak, Days, Newest, Option.Some(later), Unsent)
                : this;

        internal DailyBook WithNothingUnsent() => new(PageSeen, Streak, Days, Newest, BestLater, Option.None<DailyTry.Ended>());

        /// <summary>
        /// This book once the servers hold nothing of the player any more. No record waits for them, and an open first try goes,
        /// as its lot has to be served anew; of one that has ended the result stays, and so does all that the phone alone counts.
        /// </summary>
        internal DailyBook WithNothingOnline()
        {
            Option<DailyTry> newest = Newest.TryGet(out DailyTry? first) && first.Ending.TryGet(out DailyResult? result)
                ? Option.Some<DailyTry>(new DailyTry.Deleted(first.Lot, result))
                : Option.None<DailyTry>();
            return new(PageSeen, Streak, Days, newest, BestLater, Option.None<DailyTry.Ended>());
        }

        /// <summary>Whether the newest lot is the day's.</summary>
        internal bool HoldsTheLotOf(UtcDay day) => Newest.TryGet(out DailyTry? newest) && newest.Day == day;

        /// <summary>The best try at the newest lot so far, by its stars: the first, unless a later one earned more; None while none has ended.</summary>
        private Option<DailyResult> Best =>
            BestLater.HasValue ? BestLater
            : Newest.TryGet(out DailyTry? first) ? first.Ending
            : Option.None<DailyResult>();
    }
}
