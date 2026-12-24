using System.Collections.Generic;
using System.Linq;

namespace CoveredLot.Shared
{
    /// <summary>
    /// The randomness rule of design section 10.4, for every CoveredLot assembly: no type reference to System.Random or
    /// UnityEngine.Random. It reads the assembly's type reference table, which lists every type the assembly uses from
    /// another assembly, as both random types are; HygieneTests shows it on the planted System.Random call
    /// (dotnet/Shared/Samples/ForbiddenSamples.cs). And the one static field of Core that is ever set anew.
    /// </summary>
    internal static class CodeHygiene
    {
        /// <summary>
        /// The words Core's copy speaks (Copy.Speak): the one thing Core keeps outside its objects, as every text it says goes by
        /// it. The game sets them when it starts and when the player chooses another language, before its screens are made.
        /// </summary>
        public const string SpokenWords = "CoveredLot.Core.Copy::_words";

        public static IReadOnlyList<string> RandomTypes { get; } = new[] { "System.Random", "UnityEngine.Random" };

        /// <summary>The random types that the assembly's type reference table names, in the order of <see cref="RandomTypes"/>.</summary>
        public static IReadOnlyList<string> RandomTypeReferences(AssemblyScanner scanner) => RandomTypes.Where(scanner.References).ToList();

        /// <summary>Core's static fields that can be reassigned, but for <see cref="SpokenWords"/>.</summary>
        public static IReadOnlyList<Violation> ReassignableStaticFieldsOfCore(AssemblyScanner core) =>
            core.ReassignableStaticFields().Where(field => field.Location != SpokenWords).ToList();
    }
}
