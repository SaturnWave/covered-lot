using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;

namespace CoveredLot.Core
{
    /// <summary>The league's words (Q184 to Q190), as the design the user picked has them (Q199, docs/design-q198/STATES.md).</summary>
    public static partial class Copy
    {
        /// <summary>A player's name in the league and the duels: "Quiet Marten", a word of each list (<see cref="NameWords"/>).</summary>
        public static string NameOf(LeagueName name) =>
            NameWords.At(NameWords.First, name.First) + " " + NameWords.At(NameWords.Second, name.Second);
    }
}
