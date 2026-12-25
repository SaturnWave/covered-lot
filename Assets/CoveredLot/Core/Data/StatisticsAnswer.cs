namespace CoveredLot.Core.Data
{
    /// <summary>What Unity's statistics made of a request with events. Closed set.</summary>
    public enum StatisticsAnswer
    {
        /// <summary>They have them.</summary>
        Taken,

        /// <summary>They can't read them, and never will: sent again, they would get the same answer.</summary>
        NotUnderstood,

        /// <summary>They take nothing from the game for now, as from a project they don't know.</summary>
        Refused,

        /// <summary>There was none: the phone has no connection, or their servers were in trouble.</summary>
        NoAnswer,
    }
}
