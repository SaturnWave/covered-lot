namespace CoveredLot.Client.Paper
{
    /// <summary>How a ticket's paper ends at its head or its foot. Closed set.</summary>
    public enum PaperEdge
    {
        /// <summary>Its corners are cut.</summary>
        Cut,

        /// <summary>Its corners are square: a slip's foot, whose plates lie over them.</summary>
        Square,

        /// <summary>It is torn off a longer sheet, in teeth.</summary>
        Torn,
    }
}
