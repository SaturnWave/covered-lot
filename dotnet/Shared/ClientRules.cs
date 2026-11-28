using System;
using System.Collections.Generic;
using System.Linq;

namespace CoveredLot.Shared
{
    /// <summary>
    /// The Client's own rules (design sections 8.5 and 10.4), which UnityChecks applies to Unity's build of the Client next
    /// to <see cref="MemberBansPolicy"/>. The Client paints the pictures Core makes and passes taps back, so it:
    /// <list type="bullet">
    /// <item><description>names no member of the rules engine's JamRules, Attempt`3, LotLoader, LotText, LotSolver,
    /// LotPackBuilder or LotClues;</description></item>
    /// <item><description>calls no ToString, Parse or TryParse of a System number type, whatever provider it passes, and
    /// hands no System number type, as the parameter that takes the value, to StringBuilder's Append and Insert or to
    /// TextWriter's and Console's Write and WriteLine;</description></item>
    /// <item><description>builds no text from values: no String.Format, StringBuilder.AppendFormat or StringBuilder.AppendJoin,
    /// whichever overload and with or without a provider; no FormattableStringFactory.Create, whose FormattableString
    /// formats with the device culture; no String.Concat overload, and no TextWriter or Console Write or WriteLine overload,
    /// with an object parameter (Object, Object[] or ReadOnlySpan&lt;Object&gt;), which takes a composite format's
    /// arguments or a boxed value; and no Convert.ToString;</description></item>
    /// <item><description>calls no UnityEngine.Color or Color32 constructor and sets neither to its default value
    /// (<c>new Color()</c> or <c>default</c>, which call no constructor).</description></item>
    /// </list>
    /// The member bans refuse these members only in part: an integer's ToString, Parse and TryParse, String.Format,
    /// StringBuilder.AppendFormat and Convert.ToString of a value only without a provider or with a null one (Format and
    /// AppendFormat also when given a tuple or a pair of numbers, whatever the provider); StringBuilder's Append, Insert
    /// and AppendJoin, String.Concat and Join, and TextWriter's and Console's Write and WriteLine only when given a number
    /// or an object; and nothing of FormattableStringFactory. These rules go further for the Client, which formats and
    /// parses no number and builds no text from values: they refuse every overload of a System number type's ToString,
    /// Parse and TryParse, and of Format, AppendFormat, AppendJoin, Convert.ToString and FormattableStringFactory.Create,
    /// whatever the provider; Append, Insert and the writers given a number; and the object overloads of Concat and the
    /// writers. String.Join they leave to the bans. Like the bans they name members, so these pass both: a member outside
    /// System that formats its arguments, such as UnityEngine's Debug.Log and Debug.LogFormat; Convert's parsing; DateTime text; a
    /// mention of a rules type that uses none of its members (a local, a cast, typeof); a colour that no constructor makes,
    /// such as Color's static colours (Color.red), Color.Lerp, the conversion from Color32 or ColorUtility; and the known
    /// gaps that the remarks of <see cref="UnityBoundApiPolicy"/> list.
    /// Each rule is shown on planted samples (dotnet/Shared/Samples/ClientRuleSamples.cs) by ClientRulesTests.
    /// </summary>
    internal static class ClientRules
    {
        private const string Constructor = ".ctor";
        private const string CallsRulesCode = "the Client calls no rules code; Core drives the engine";
        private const string MakesNumberText = "the Client formats and parses no number; Core makes every text it shows";
        private const string BuildsTextFromValues = "the Client builds no text from values; Core makes every text it shows";
        private const string ConstructsColour = "the Client constructs no colour; every colour lives in CoveredLot.uss";

        /// <summary>The members that build text from their arguments, whichever overload: Type::Member.</summary>
        private static readonly IReadOnlySet<string> TextFromValues = new HashSet<string>(StringComparer.Ordinal)
        {
            "System.String::Format", "System.Text.StringBuilder::AppendFormat", "System.Text.StringBuilder::AppendJoin",
            "System.Runtime.CompilerServices.FormattableStringFactory::Create", "System.Convert::ToString",
        };

        /// <summary>
        /// The members that build text from their arguments in each overload with an object parameter (Type::Member): the
        /// objects of String.Concat, and a writer's composite format arguments or boxed value.
        /// </summary>
        private static readonly IReadOnlySet<string> TextFromObjects = new HashSet<string>(StringComparer.Ordinal)
        {
            "System.String::Concat", "System.IO.TextWriter::Write", "System.IO.TextWriter::WriteLine",
            "System.Console::Write", "System.Console::WriteLine",
        };

        private static readonly IReadOnlySet<string> NumberTextMembers = new HashSet<string>(StringComparer.Ordinal)
        {
            "ToString", "Parse", "TryParse",
        };

        /// <summary>
        /// The members that write the text of a value they are given (Type::Member), each with the position of the parameter
        /// that takes the value: StringBuilder.Insert takes its index first, and an Int32 index makes no text.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, int> ValueParameterOfWriters = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["System.Text.StringBuilder::Append"] = 0,
            ["System.Text.StringBuilder::Insert"] = 1,
            ["System.IO.TextWriter::Write"] = 0,
            ["System.IO.TextWriter::WriteLine"] = 0,
            ["System.Console::Write"] = 0,
            ["System.Console::WriteLine"] = 0,
        };

        /// <summary>The System number types: the integers, the floating-point types and decimal, native-sized and big integers.</summary>
        private static readonly IReadOnlySet<string> NumberTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "System.Byte", "System.SByte", "System.Int16", "System.UInt16", "System.Int32", "System.UInt32",
            "System.Int64", "System.UInt64", "System.Int128", "System.UInt128", "System.IntPtr", "System.UIntPtr",
            "System.Half", "System.Single", "System.Double", "System.Decimal", "System.Numerics.BigInteger",
        };

        /// <summary>The parameter types of an overload that takes objects, as signatures display them.</summary>
        private static readonly IReadOnlySet<string> ObjectParameters = new HashSet<string>(StringComparer.Ordinal)
        {
            "System.Object", "System.Object[]", "System.ReadOnlySpan`1<System.Object>",
        };

        private static readonly IReadOnlySet<string> ColourTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "UnityEngine.Color", "UnityEngine.Color32",
        };

        /// <summary>The rules engine's types whose members the Client may not name, generic arguments stripped.</summary>
        public static IReadOnlyList<string> RulesTypes { get; } = new[]
        {
            "PuzzleCore.Jam.JamRules", "PuzzleCore.Play.Attempt`3", "PuzzleCore.Jam.LotLoader", "PuzzleCore.Jam.LotText",
            "PuzzleCore.Jam.LotSolver", "PuzzleCore.Jam.LotPackBuilder", "PuzzleCore.Jam.LotClues",
        };

        /// <summary>Every use that breaks one of the rules, at its method and IL offset, with the member and the rule.</summary>
        public static IReadOnlyList<Violation> Violations(AssemblyScanner client)
        {
            IEnumerable<Violation> memberUses = client.LocatedMemberUses().SelectMany(ViolationsOf);
            IEnumerable<Violation> defaultColours = client.DefaultedStructs()
                .Where(site => ColourTypes.Contains(site.TypeName))
                .Select(site => new Violation { Location = site.Location, Reason = "the default value of " + site.TypeName + ": " + ConstructsColour });
            return memberUses.Concat(defaultColours).ToList();
        }

        private static IEnumerable<Violation> ViolationsOf(LocatedMemberUse located) =>
            ReasonsAgainst(located.Use).Select(reason => new Violation { Location = located.Location, Reason = located.Use.Display + ": " + reason });

        private static IEnumerable<string> ReasonsAgainst(MemberUse use)
        {
            string type = use.DeclaringType.DefinitionName;
            string member = type + "::" + use.MemberName;
            if (RulesTypes.Contains(type, StringComparer.Ordinal))
            {
                yield return CallsRulesCode;
            }

            bool writesANumber = ValueParameterOfWriters.TryGetValue(member, out int valueParameter)
                && valueParameter < use.Parameters.Count
                && NumberTypes.Contains(use.Parameters[valueParameter].Display);
            if ((NumberTypes.Contains(type) && NumberTextMembers.Contains(use.MemberName)) || writesANumber)
            {
                yield return MakesNumberText;
            }

            bool formatsObjects = TextFromObjects.Contains(member) && use.Parameters.Any(parameter => ObjectParameters.Contains(parameter.Display));
            if (TextFromValues.Contains(member) || formatsObjects)
            {
                yield return BuildsTextFromValues;
            }

            if (ColourTypes.Contains(type) && use.MemberName == Constructor)
            {
                yield return ConstructsColour;
            }
        }
    }
}
