using System;
using System.Collections.Generic;
using System.Globalization;

namespace CoveredLot.EditorTools
{
    /// <summary>
    /// What a release build was asked for (P12 item 9), read from the editor's command line: the App Bundle's path
    /// (-buildOutput, which the CLI forwards from --output-path), the version's name and code (-versionName,
    /// -versionCode), whom the bundle is for (-bundleFor: play, or check), and whether it holds Google Play's billing,
    /// Google's ads and Google Play Games (-billing, -ads and -playGames: yes, or no). No signing key or password reaches the
    /// editor: tools/build-release.sh signs the bundle with the upload key after Unity has built it. A bundle for Play carries
    /// no text blank still to be filled (the user's details, which tools/build-release.sh fills from a blanks file outside the
    /// repository, P12-8), so it is refused while one is, and so is one with Google Play's billing and without its key, with
    /// Google's ads and its ids for tests, or with Google Play Games and without the game's ids there.
    /// Closed set: a request, or the problem that stopped it.
    /// </summary>
    public abstract class ReleaseRequest
    {
        /// <summary>The highest version code Google Play accepts.</summary>
        public const int MostVersionCode = 2_100_000_000;

        /// <summary>The longest version name: the play data's build name holds at most 64 characters.</summary>
        private const int MostNameLength = 64;

        /// <summary>The argument that says yes or no to each part of Google's, and the part as a problem names it.</summary>
        private static readonly (string Argument, GoogleParts Part, string What)[] PartArguments =
        {
            ("-billing", GoogleParts.Billing, "Google Play's billing"),
            ("-ads", GoogleParts.Ads, "Google's ads"),
            ("-playGames", GoogleParts.PlayGames, "Google Play Games"),
        };

        private ReleaseRequest()
        {
        }

        /// <summary>
        /// The request the arguments make, or why they make none: a missing or empty argument, a path not ending in .aab,
        /// a version name that is not a letter or a digit followed by at most 63 letters, digits and . _ + -, a version code
        /// that is not plain digits from 1 to <see cref="MostVersionCode"/>, a bundle for neither Play nor a check, one that is
        /// neither to hold a part of Google's nor to go without it, or a bundle for Play while
        /// <paramref name="unfilledBlanks"/> names a text blank still to be filled, or with a part that is not ready for it.
        /// </summary>
        /// <param name="arguments">The editor's command line.</param>
        /// <param name="unfilledBlanks">The texts' blanks still to be filled, by their names (Copy.UnfilledBlanks).</param>
        /// <param name="readyForPlay">
        /// The parts of Google's for which the build has what a bundle for Play needs with them: Google Play's key, the ads' own ids,
        /// and the game's in Google Play Games.
        /// </param>
        public static ReleaseRequest Of(string[] arguments, IReadOnlyList<string> unfilledBlanks, GoogleParts readyForPlay)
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

            GoogleParts parts = GoogleParts.None;
            foreach ((string argument, GoogleParts part, string what) in PartArguments)
            {
                string? answer = ValueOf(arguments, argument);
                if (answer != "yes" && answer != "no")
                {
                    return new Problem(argument + " must be yes (the bundle holds " + what + ") or no; run tools/build-release.sh");
                }

                parts |= answer == "yes" ? part : GoogleParts.None;
            }

            string? unready = bundle == ReleaseBundle.ForPlay ? WhyNotForPlay(unfilledBlanks, parts & ~readyForPlay) : null;
            return unready == null ? new Valid(output, name, versionCode, bundle, parts) : new Problem(unready);
        }

        /// <summary>What a bundle for Play still lacks; null when it lacks nothing.</summary>
        /// <param name="unfilledBlanks">The texts' blanks still to be filled.</param>
        /// <param name="unready">The parts of Google's it is to hold without what they need from the user's accounts there.</param>
        private static string? WhyNotForPlay(IReadOnlyList<string> unfilledBlanks, GoogleParts unready)
        {
            const string FromTheBlanksFile = "from the blanks file it is given with --blanks";
            if (unfilledBlanks.Count > 0)
            {
                return "a bundle for Play carries no text blank still to be filled, and these are: " + string.Join(", ", unfilledBlanks)
                    + "; tools/build-release.sh fills them " + FromTheBlanksFile;
            }

            if (unready.HasFlag(GoogleParts.Billing))
            {
                return "a bundle for Play with Google Play's billing needs its key, or it could not tell what Google has signed;"
                    + " tools/build-release.sh takes it " + FromTheBlanksFile;
            }

            if (unready.HasFlag(GoogleParts.Ads))
            {
                return "a bundle for Play with Google's ads needs the game's own ids at AdMob, or it would show ads for tests;"
                    + " tools/build-release.sh takes them " + FromTheBlanksFile;
            }

            return unready.HasFlag(GoogleParts.PlayGames)
                ? "a bundle for Play with Google Play Games needs the game's ids there, or it would offer no link; tools/build-release.sh takes them " + FromTheBlanksFile
                : null;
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
            public Valid(string output, string versionName, int versionCode, ReleaseBundle bundle, GoogleParts parts)
            {
                Output = output;
                VersionName = versionName;
                VersionCode = versionCode;
                Bundle = bundle;
                Parts = parts;
            }

            public string Output { get; }

            public string VersionName { get; }

            public int VersionCode { get; }

            public ReleaseBundle Bundle { get; }

            /// <summary>What the bundle holds of Google's (<see cref="GooglePartsInBuild"/>).</summary>
            public GoogleParts Parts { get; }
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
