using System;
using System.Collections.Generic;
using System.Globalization;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// What a release build was asked for (P12 item 9), read from the editor's command line: the App Bundle's path
    /// (-buildOutput, which the CLI forwards from --output-path), the version's name and code (-versionName,
    /// -versionCode), and whom the bundle is for (-bundleFor: play, or check). No key or password reaches the editor:
    /// tools/build-release.sh signs the bundle with the upload key after Unity has built it. A bundle for Play carries no
    /// text blank still to be filled (the user's details, which are to come from outside the repository at build time;
    /// P12-8, a step still to be built), so it is refused while one is. Closed set: a request, or the problem that stopped
    /// it.
    /// </summary>
    public abstract class ReleaseRequest
    {
        /// <summary>The highest version code Google Play accepts.</summary>
        public const int MostVersionCode = 2_100_000_000;

        /// <summary>The longest version name: the play data's build name holds at most 64 characters.</summary>
        private const int MostNameLength = 64;

        private ReleaseRequest()
        {
        }

        /// <summary>
        /// The request the arguments make, or why they make none: a missing or empty argument, a path not ending in .aab,
        /// a version name that is not a letter or a digit followed by at most 63 letters, digits and . _ + -, a version code
        /// that is not plain digits from 1 to <see cref="MostVersionCode"/>, a bundle for neither Play nor a check, or a
        /// bundle for Play while <paramref name="unfilledBlanks"/> names a text blank still to be filled.
        /// </summary>
        /// <param name="arguments">The editor's command line.</param>
        /// <param name="unfilledBlanks">The texts' blanks still to be filled, by their names (Copy.UnfilledBlanks).</param>
        public static ReleaseRequest Of(string[] arguments, IReadOnlyList<string> unfilledBlanks)
        {
            string? output = ValueOf(arguments, "-buildOutput");
            string? name = ValueOf(arguments, "-versionName");
            string? code = ValueOf(arguments, "-versionCode");
            if (output is null || !output.EndsWith(".aab", StringComparison.Ordinal))
            {
                return new Problem("no -buildOutput path ending in .aab was given; run tools/build-release.sh");
            }

            if (name is null || !IsVersionName(name))
            {
                return new Problem("-versionName must be a letter or a digit, then at most 63 letters, digits and . _ + -");
            }

            if (code is null || !TryVersionCode(code, out int versionCode))
            {
                return new Problem("-versionCode must be plain digits from 1 to " + MostVersionCode.ToString(CultureInfo.InvariantCulture));
            }

            ReleaseBundle bundle;
            switch (ValueOf(arguments, "-bundleFor"))
            {
                case "play":
                    bundle = ReleaseBundle.ForPlay;
                    break;
                case "check":
                    bundle = ReleaseBundle.PipelineCheck;
                    break;
                default:
                    return new Problem("-bundleFor must be play (the bundle Play gets) or check (a check of the pipeline); run tools/build-release.sh");
            }

            if (bundle == ReleaseBundle.ForPlay && unfilledBlanks.Count > 0)
            {
                return new Problem("a bundle for Play carries no text blank still to be filled, and these are: " + string.Join(", ", unfilledBlanks)
                    + "; their values are to come from outside the repository at build time (P12-8), a step still to be built");
            }

            return new Valid(output, name, versionCode, bundle);
        }

        /// <summary>The value after the argument; null when the argument is missing, last, or followed by an empty value.</summary>
        private static string? ValueOf(string[] arguments, string name)
        {
            int index = Array.IndexOf(arguments, name);
            return index >= 0 && index + 1 < arguments.Length && arguments[index + 1].Length > 0 ? arguments[index + 1] : null;
        }

        private static bool IsVersionName(string name)
        {
            bool isName = name.Length > 0 && name.Length <= MostNameLength && IsLetterOrDigit(name[0]);
            foreach (char character in name)
            {
                isName &= IsLetterOrDigit(character) || character == '.' || character == '_' || character == '+' || character == '-';
            }

            return isName;
        }

        private static bool IsLetterOrDigit(char character) =>
            (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z') || (character >= '0' && character <= '9');

        private static bool TryVersionCode(string digits, out int code)
        {
            code = 0;
            bool isPlain = digits.Length > 0 && digits.Length <= 10 && digits[0] != '0';
            foreach (char digit in digits)
            {
                isPlain &= digit >= '0' && digit <= '9';
            }

            return isPlain && int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out code) && code <= MostVersionCode;
        }

        /// <summary>A release build to make.</summary>
        public sealed class Valid : ReleaseRequest
        {
            public Valid(string output, string versionName, int versionCode, ReleaseBundle bundle)
            {
                Output = output;
                VersionName = versionName;
                VersionCode = versionCode;
                Bundle = bundle;
            }

            public string Output { get; }

            public string VersionName { get; }

            public int VersionCode { get; }

            public ReleaseBundle Bundle { get; }
        }

        /// <summary>Why no build is made.</summary>
        public sealed class Problem : ReleaseRequest
        {
            public Problem(string reason) => Reason = reason;

            public string Reason { get; }
        }
    }

    /// <summary>Whom a release bundle is for: Play's testers, or a check of the pipeline, which never leaves the machine.</summary>
    public enum ReleaseBundle
    {
        /// <summary>The bundle Play gets, which tools/build-release.sh signs with the upload key.</summary>
        ForPlay,

        /// <summary>A check of the pipeline: the bundle keeps the debug key's signature, which Play refuses.</summary>
        PipelineCheck,
    }
}
