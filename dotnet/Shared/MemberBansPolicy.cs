using System.Collections.Generic;

namespace CoveredLot.Shared
{
    /// <summary>
    /// The member bans of <see cref="UnityBoundApiPolicy"/> alone, with every platform type allowed, ported from the engine
    /// (SaturnWave/puzzle-engine, tests/PuzzleCore.Tests/Support/MemberBansPolicy.cs): for code that may use UnityEngine,
    /// files and the clock, such as the Unity-built Client and Editor assemblies, which UnityChecks scans with it. Refused:
    /// the members the bans name for culture-dependent text and text order (an interpolated integer, an integer formatted
    /// through Object.ToString, and a number or an object formatted by a TextWriter, Console or Convert.ToString
    /// included), StringBuilder.AppendLine's platform newline, randomized hashing, thread identity, enumeration in hash
    /// order and unstable sorts; a null provider or culture and a StringComparison other than a constant Ordinal or
    /// OrdinalIgnoreCase, given to any member, and a null comparer where a ban judges the comparer; and the hash-order
    /// rules of <see cref="UnorderedSequences"/>. Under every policy the scan also refuses native-sized integers and native
    /// calls. Not refused: what only the allowlist keeps out of Unity-bound code, such as text and parsing of float,
    /// double, decimal and DateTime, HashCode, and the other ways to the device culture (NumberFormatInfo.CurrentInfo,
    /// Thread.CurrentCulture, CultureInfo.DefaultThreadCurrentCulture), nor the known gaps that the remarks of the
    /// Unity-bound policy list. Code that may use those needs rules of its own next to this policy, such as the Client's
    /// (<see cref="ClientRules"/>, design section 10.4).
    /// </summary>
    internal sealed class MemberBansPolicy : IPlatformApiPolicy
    {
        private MemberBansPolicy()
        {
        }

        public static MemberBansPolicy Default { get; } = new MemberBansPolicy();

        public string RefusedTypeReason => "is refused (never: this policy refuses no type)";

        public bool IsTypeAllowed(string typeName) => true;

        public IEnumerable<string> MemberViolations(MemberUse use, CallerContext caller) => UnityBoundApiPolicy.Default.BannedMemberUses(use, caller);
    }
}
