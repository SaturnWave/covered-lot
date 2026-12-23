namespace CoveredLot.Client.Paper
{
    /// <summary>Why one of a ticket's stubs is missing from its paper. Closed set.</summary>
    public enum MissingStub
    {
        /// <summary>It is not printed yet.</summary>
        NotPrinted,

        /// <summary>It was torn out.</summary>
        TornOut,
    }
}
