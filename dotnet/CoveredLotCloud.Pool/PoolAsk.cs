namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// What a fill is asked for: which pool, and how much of it. Each pool's runs draw their pack ids with the pool's own
    /// start, which tools/scan-before-push.sh refuses in a commit followed by the 32 hex digits of a run's secret.
    /// </summary>
    public abstract record PoolAsk
    {
        private PoolAsk()
        {
        }

        /// <summary>How a run's pack id for this pool starts.</summary>
        public abstract string PackPrefix { get; }

        /// <summary>The Daily Lot's pool (Q99): a board for each day from today on, today's first, up to the count of days.</summary>
        public sealed record Days(int Count) : PoolAsk
        {
            public override string PackPrefix => "dailypool-";
        }

        /// <summary>The duels' pool (docs/duel-server.md section 1): at least the count of boards left to hand out.</summary>
        public sealed record DuelBoards(int Count) : PoolAsk
        {
            public override string PackPrefix => "duelpool-";
        }
    }
}
