using System;
using System.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// The name a phone goes by in the copy of its player's progress: 32 lower-case hexadecimal digits, drawn at random the
    /// first time the phone is linked. An installation of its own has one of its own. It tells nothing of the phone or of the
    /// player.
    /// </summary>
    public sealed class PhoneId : IEquatable<PhoneId>
    {
        public const int Length = 32;

        private PhoneId(string text) => Text = text;

        public string Text { get; }

        public static Option<PhoneId> Parse(string text) =>
            text.Length == Length && text.All(digit => digit is (>= '0' and <= '9') or (>= 'a' and <= 'f')) ? Option.Some(new PhoneId(text)) : Option.None<PhoneId>();

        public bool Equals(PhoneId? other) => other is not null && string.Equals(Text, other.Text, StringComparison.Ordinal);

        public override bool Equals(object? obj) => Equals(obj as PhoneId);

        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Text);

        public override string ToString() => Text;
    }
}
