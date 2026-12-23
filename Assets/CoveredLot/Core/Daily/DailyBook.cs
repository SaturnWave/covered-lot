using PuzzleCore;

namespace CoveredLot.Core.Daily
{
    /// <summary>
    /// What the phone keeps of the player's Daily Lot: the first try at the newest lot served, an earlier day's that still
    /// waits for the server, the days played, whether the player has been on the page, which takes the NEW off its ticket,
    /// and whether they see their streak. Immutable; the desk turns it over (<see cref="DailyDesk"/>), and
    /// <see cref="DailyBookJson"/> writes it.
    /// </summary>
    public sealed class DailyBook
    {
        internal DailyBook(bool pageSeen, StreakSwitch streak, DailyDays days, Option<DailyTry> newest, Option<DailyTry.Ended> unsent)
        {
            PageSeen = pageSeen;
            Streak = streak;
            Days = days;
            Newest = newest;
            Unsent = unsent;
        }

        /// <summary>A player's before their first visit.</summary>
        public static DailyBook Empty { get; } =
            new(pageSeen: false, StreakSwitch.On, DailyDays.None, Option.None<DailyTry>(), Option.None<DailyTry.Ended>());

        /// <summary>Whether the player has been on the Daily Lot's page.</summary>
        public bool PageSeen { get; }

        /// <summary>Whether the page shows the player's days in a row: on, until they turn it off.</summary>
        public StreakSwitch Streak { get; }

        public DailyDays Days { get; }

        /// <summary>The first try at the newest lot the server has served; None before the first.</summary>
        public Option<DailyTry> Newest { get; }

        /// <summary>
        /// An earlier day's first try whose record still waits for the server, which takes it until the end of the day after
        /// its own; None when none waits.
        /// </summary>
        public Option<DailyTry.Ended> Unsent { get; }

        internal DailyBook WithPageSeen() => new(pageSeen: true, Streak, Days, Newest, Unsent);

        internal DailyBook WithStreak(StreakSwitch streak) => new(PageSeen, streak, Days, Newest, Unsent);

        internal DailyBook WithDays(DailyDays days) => new(PageSeen, Streak, days, Newest, Unsent);

        /// <summary>
        /// This book with the try as the newest. One of an earlier day before it goes: an open one is over with its day, and
        /// one that waits for the server waits on as <see cref="Unsent"/>.
        /// </summary>
        internal DailyBook WithTry(DailyTry next)
        {
            bool waitsOn = Newest.TryGet(out DailyTry? before) && before.Day != next.Day && before is DailyTry.Ended;
            return new(PageSeen, Streak, Days, Option.Some(next), waitsOn ? Option.Some((DailyTry.Ended)before!) : Unsent);
        }

        internal DailyBook WithNothingUnsent() => new(PageSeen, Streak, Days, Newest, Option.None<DailyTry.Ended>());
    }
}
