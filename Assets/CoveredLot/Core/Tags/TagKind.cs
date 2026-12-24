namespace CoveredLot.Core.Tags
{
    /// <summary>
    /// What a tag on a covered piece tells of the piece's colour. A player meets the kinds one after another, and each has a card
    /// that explains it once (Q230, Q234). Closed set.
    /// </summary>
    public enum TagKind
    {
        /// <summary>A colour it does not have: "not R".</summary>
        NotAColour,

        /// <summary>That it has the colour of the first piece in its way: "same as ahead".</summary>
        SameAsAhead,

        /// <summary>That the first piece in its way has another one: "differs from ahead".</summary>
        DiffersFromAhead,

        /// <summary>How many pieces of a colour touch it: "touches 2 Y".</summary>
        TouchesAColour,
    }
}
