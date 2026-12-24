namespace CoveredLot.Core.Stats
{
    /// <summary>
    /// The covered levels a player has won, and how many of them without Insight (Q105): every one but those whose cover it had
    /// lifted before their first win. Insight costs a win nothing, so this is only something to be proud of.
    /// </summary>
    public sealed class CoveredWins
    {
        internal CoveredWins(int levels, int withoutInsight)
        {
            Levels = levels;
            WithoutInsight = withoutInsight;
        }

        /// <summary>The covered levels won, at least one.</summary>
        public int Levels { get; }

        public int WithoutInsight { get; }
    }
}
