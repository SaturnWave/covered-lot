namespace CoveredLot.Core.Development
{
    /// <summary>A lot whose first tag of a new kind brings the card that explains it (<see cref="NewTagSamples"/>). Closed set.</summary>
    public enum NewTagSample
    {
        /// <summary>The first kind: "not R".</summary>
        NotAColour,

        SameAsAhead,

        /// <summary>"differs from ahead", on the second row of the list.</summary>
        DiffersFromAhead,

        /// <summary>"touches 2 G".</summary>
        TouchesTwo,

        /// <summary>"touches 1 P", beside tags that count none.</summary>
        TouchesOne,

        /// <summary>"touches 0 B", the lot's only tag that counts.</summary>
        TouchesNone,

        /// <summary>"touches 3 P".</summary>
        TouchesThree,
    }
}
