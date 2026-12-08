namespace CoveredLot.Core.Session
{
    /// <summary>An answer of the engine's fail analysis, with what its solves cost (P12 item 10's debug overlay).</summary>
    public sealed class CostedAnswer<T>
        where T : notnull
    {
        public CostedAnswer(T answer, SolveCost cost)
        {
            Answer = answer;
            Cost = cost;
        }

        public T Answer { get; }

        public SolveCost Cost { get; }
    }
}
