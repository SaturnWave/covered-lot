namespace CoveredLot.Core.Online
{
    /// <summary>How a rated duel changed the player's rating: their shown rating before it and after it (Q194).</summary>
    public readonly struct DuelRatingChange
    {
        public DuelRatingChange(int before, int after)
        {
            Before = before;
            After = after;
        }

        public int Before { get; }

        public int After { get; }
    }
}
