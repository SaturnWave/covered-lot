namespace CoveredLotCloud
{
    /// <summary>
    /// The Daily Lot's hidden pool (Q99): one Private custom item, which only a server reaches, with one key for each day,
    /// its key (<see cref="DailyDay.Key"/>), holding that day's <see cref="PoolBoard"/>. tools/daily-pool.sh writes it, and
    /// the module serves a day's board on that day alone.
    /// </summary>
    public static class DailyPoolItem
    {
        /// <summary>The item's custom id.</summary>
        public const string CustomId = StoredNames.Start + "daily-pool";
    }
}
