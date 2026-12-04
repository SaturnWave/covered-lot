using System.Globalization;
using PuzzleCore;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// Whole numbers as the play data's text files write them (P12 item 8): plain ASCII digits, with no sign, no space and
    /// no leading zero but in 0 itself, never by the device's culture.
    /// </summary>
    internal static class PlainDigits
    {
        /// <summary>The most digits a number may have: long.MaxValue's.</summary>
        private const int MostDigits = 19;

        public static string Write(long number) => number.ToString(CultureInfo.InvariantCulture);

        /// <summary>The number the text holds when it is plain digits and at most <paramref name="most"/>; None otherwise.</summary>
        public static Option<long> Read(string digits, long most)
        {
            bool isPlain = digits.Length > 0 && digits.Length <= MostDigits && (digits.Length == 1 || digits[0] != '0');
            foreach (char digit in digits)
            {
                isPlain &= digit >= '0' && digit <= '9';
            }

            return isPlain && long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out long number) && number <= most
                ? Option.Some(number)
                : Option.None<long>();
        }
    }
}
