using System;
using PuzzleCore;

namespace CoveredLot.Core.Online
{
    /// <summary>How the answers' readers read a closed set's value back from its name on the wire, through the set's own spelling.</summary>
    internal static class WireNames
    {
        /// <summary>The case whose name, as <paramref name="nameOf"/> spells it, is the text; None for any other text.</summary>
        public static Option<T> Named<T>(ReadOnlyArray<T> cases, Func<T, string> nameOf, string name)
        {
            foreach (T item in cases)
            {
                if (string.Equals(nameOf(item), name, StringComparison.Ordinal))
                {
                    return Option.Some(item);
                }
            }

            return Option.None<T>();
        }
    }
}
