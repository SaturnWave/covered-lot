using System;
using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// A digit for each slot of a pack, from slot 0 to the last whose digit is not 0: its level's stars, or a mark on it.
    /// Immutable.
    /// </summary>
    internal sealed class SlotDigits
    {
        private SlotDigits(string text) => Text = text;

        internal static SlotDigits None { get; } = new(string.Empty);

        internal string Text { get; }

        /// <summary>One more than the last slot whose digit is not 0; 0 while there is none.</summary>
        internal int Count => Text.Length;

        /// <summary>The digits the text writes; None when one of them is no digit up to the highest, when the last is 0, or when they are more than there are slots.</summary>
        internal static Option<SlotDigits> Kept(string text, int highest)
        {
            bool endsOnAMark = text.Length == 0 || text[text.Length - 1] != '0';
            bool reads = text.Length <= LevelsReached.MostSlots && endsOnAMark && text.All(digit => digit >= '0' && digit <= '0' + highest);
            return reads ? Option.Some(new SlotDigits(text)) : Option.None<SlotDigits>();
        }

        /// <summary>The digits of the slots, given from slot 0: each from 0 to 9.</summary>
        internal static SlotDigits Of(int[] digits)
        {
            int count = digits.Length;
            while (count > 0 && digits[count - 1] == 0)
            {
                count--;
            }

            return new SlotDigits(new string(digits.Take(count).Select(digit => (char)('0' + digit)).ToArray()));
        }

        /// <summary>The slot's digit: 0 past the last.</summary>
        internal int At(int slot) => slot < Text.Length ? Text[slot] - '0' : 0;

        /// <summary>Whether every slot marked here is marked there too.</summary>
        internal bool AreWithin(SlotDigits other) => Text.Select((digit, slot) => digit == '0' || other.At(slot) > 0).All(isMarkedThere => isMarkedThere);

        /// <summary>The higher of the two digits of each slot.</summary>
        internal SlotDigits JoinedWith(SlotDigits other)
        {
            var digits = new int[Math.Max(Count, other.Count)];
            for (int slot = 0; slot < digits.Length; slot++)
            {
                digits[slot] = Math.Max(At(slot), other.At(slot));
            }

            return Of(digits);
        }
    }
}
