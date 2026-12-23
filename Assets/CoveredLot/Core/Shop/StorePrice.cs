using System;
using System.Globalization;
using System.Linq;
using PuzzleCore;
using PuzzleMeta;

namespace CoveredLot.Core.Shop
{
    /// <summary>
    /// What a product costs the player: the price in the store's own words, which are shown as they came, and the same as an
    /// amount, from which the worth of a gold price follows (K24).
    /// </summary>
    public sealed class StorePrice
    {
        /// <summary>No currency splits its unit finer than this.</summary>
        private const int MostDecimals = 4;

        private static readonly char[] Digits = { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' };

        /// <param name="text">The price as the store writes it for this player: "$1.99", "1.299,00 TL".</param>
        /// <param name="amount">The same as an amount of the currency's smallest parts: 199.</param>
        /// <param name="decimals">How many digits of the amount stand after the currency's decimal point: 2 for dollars, 0 for yen.</param>
        public StorePrice(string text, Money amount, int decimals)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("The store writes a price in some words.", nameof(text));
            }

            if (amount.MinorUnits == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Nothing the store sells is free.");
            }

            if (decimals < 0 || decimals > MostDecimals)
            {
                throw new ArgumentOutOfRangeException(nameof(decimals), decimals, "A currency has 0 to 4 decimals.");
            }

            Text = text;
            Amount = amount;
            Decimals = decimals;
        }

        public string Text { get; }

        public Money Amount { get; }

        public int Decimals { get; }

        /// <summary>
        /// Another amount of the same currency in this price's manner: "$6.97" beside "$1.99". A price that leaves the last
        /// decimals of its currency out has them left out here too, the amount rounded up. Where the price is not its amount in
        /// plain digits, the currency's code stands before the amount instead: "USD 6.97".
        /// </summary>
        public string Written(Money other)
        {
            if (other.Currency != Amount.Currency)
            {
                throw new ArgumentException("Only an amount of the price's own currency can be written as the price is.", nameof(other));
            }

            int start = Text.IndexOfAny(Digits);
            string figure = start < 0 ? string.Empty : Text.Substring(start, Text.LastIndexOfAny(Digits) - start + 1);
            if (!DecimalsShownIn(figure).TryGet(out int shown))
            {
                return other.Currency.Iso4217 + " " + FigureOf(other.MinorUnits, Decimals, point: ".", apart: string.Empty);
            }

            bool hasPoint = shown > 0;
            string point = hasPoint ? figure.Substring(figure.Length - shown - 1, 1) : string.Empty;
            string whole = hasPoint ? figure.Substring(0, figure.Length - shown - 1) : figure;
            string apart = new string(whole.Where(character => !IsDigit(character)).Take(1).ToArray());
            long parts = Quotient(other.MinorUnits, TenToThe(Decimals - shown));
            return Text.Substring(0, start) + FigureOf(parts, shown, point, apart) + Text.Substring(start + figure.Length);
        }

        /// <summary>
        /// How many of the currency's decimals the figure shows: all of them, "1.99", or fewer where the rest are zeros that the
        /// store leaves out, "29.000" for 29,000 rupiah. None when the figure's digits are not the amount's.
        /// </summary>
        private Option<int> DecimalsShownIn(string figure)
        {
            string digits = new string(figure.Where(IsDigit).ToArray()).TrimStart('0');
            for (int shown = Decimals; shown >= 0; shown--)
            {
                long leftOut = TenToThe(Decimals - shown);
                bool isTheAmount = Amount.MinorUnits % leftOut == 0 && digits == Plain(Amount.MinorUnits / leftOut);
                bool hasItsPoint = shown == 0 || (figure.Length > shown + 1 && !IsDigit(figure[figure.Length - shown - 1]));
                if (isTheAmount && hasItsPoint)
                {
                    return Option.Some(shown);
                }
            }

            return Option.None<int>();
        }

        /// <summary>So many parts of a unit as a figure, its decimals after the point and its thousands apart by the mark, if there is one.</summary>
        private static string FigureOf(long parts, int decimals, string point, string apart)
        {
            long unit = TenToThe(decimals);
            string whole = apart.Length == 0
                ? Plain(parts / unit)
                : (parts / unit).ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", apart, StringComparison.Ordinal);
            return decimals == 0 ? whole : whole + point + Plain(parts % unit).PadLeft(decimals, '0');
        }

        /// <summary>The value in units, rounded up.</summary>
        private static long Quotient(long value, long unit) => (value + unit - 1) / unit;

        private static long TenToThe(int power) => power == 0 ? 1 : 10 * TenToThe(power - 1);

        private static bool IsDigit(char character) => character >= '0' && character <= '9';

        private static string Plain(long number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
