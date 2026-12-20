using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PuzzleCore;

namespace CoveredLot.Core.Testing
{
    /// <summary>
    /// The owner's code as the game knows it (P12): only its SHA-256, so the public repository does not give the code away;
    /// the code itself is kept off every repository. It turns on the owner's mode: the free level list, Play again and both
    /// forms (and, from P12's item 10, the debug overlay).
    /// </summary>
    public sealed class OwnerCode
    {
        private readonly string _sha256;

        /// <param name="sha256">The SHA-256 of the code in capitals, as 64 lower-case hex digits.</param>
        public OwnerCode(string sha256)
        {
            if (sha256.Length != 64 || !IsLowerHex(sha256))
            {
                throw new ArgumentException("An owner code's SHA-256 is 64 lower-case hex digits.", nameof(sha256));
            }

            _sha256 = sha256;
        }

        /// <summary>The owner's code of the game the repository builds.</summary>
        public static OwnerCode Shipped { get; } = new("40e2cb116771c47af113efd21c6a7161ec0cd8192f76dd705f61017953b414ab");

        /// <summary>Whether the code, as <see cref="TypedCode"/> leaves it (in capitals, without spaces, dashes or format characters), has this SHA-256.</summary>
        public bool Matches(string normalized) => string.Equals(Sha256Of(normalized), _sha256, StringComparison.Ordinal);

        /// <summary>The SHA-256 of the text's UTF-8 bytes, as lower-case hex.</summary>
        public static string Sha256Of(string text)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(text));
                var hex = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash)
                {
                    hex.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                }

                return hex.ToString();
            }
        }

        private static bool IsLowerHex(string text)
        {
            foreach (char character in text)
            {
                bool isHexDigit = (character >= '0' && character <= '9') || (character >= 'a' && character <= 'f');
                if (!isHexDigit)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>What a code typed at first launch is (P12): a tester's code, the owner's code, or neither. Closed.</summary>
    public abstract class CodeEntry
    {
        private CodeEntry()
        {
        }

        /// <summary>
        /// What the typed text is: the owner's code when its capitals, without spaces, dashes or format characters, match
        /// it; otherwise a tester's code when it parses as one; otherwise NotACode.
        /// </summary>
        public static CodeEntry Read(string typed, OwnerCode owner)
        {
            if (owner.Matches(TypedCode.Normalized(typed)))
            {
                return new Owner();
            }

            return TesterCode.Parse(typed).TryGet(out TesterCode? code) ? new Tester(code) : new NotACode();
        }

        /// <summary>A tester's code, which names the tester's form.</summary>
        public sealed class Tester : CodeEntry
        {
            internal Tester(TesterCode code) => Code = code;

            public TesterCode Code { get; }
        }

        /// <summary>The owner's code.</summary>
        public sealed class Owner : CodeEntry
        {
            internal Owner()
            {
            }
        }

        /// <summary>Neither: a typing slip, or no code at all. The screen asks for the code again.</summary>
        public sealed class NotACode : CodeEntry
        {
            internal NotACode()
            {
            }
        }
    }
}
