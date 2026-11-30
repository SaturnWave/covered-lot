using System;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using PuzzleCore;

namespace CoveredLot.Core.Testing
{
    /// <summary>
    /// What the install keeps between launches (P12): who plays and the number of the next level to play. It stays on the
    /// phone only, so a reinstall starts again from the code screen; the same code brings the same form back, from Level 1,
    /// and the analysis flags boards a tester plays again.
    /// </summary>
    public sealed class TestSave : IEquatable<TestSave>
    {
        public TestSave(TestPlayer player, LevelNumber next)
        {
            Player = player;
            Next = next;
        }

        public TestPlayer Player { get; }

        /// <summary>The next level the player plays: Level 1 at first, one past the last once every level is done.</summary>
        public LevelNumber Next { get; }

        /// <summary>A new player's save: Level 1 next.</summary>
        public static TestSave Start(TestPlayer player) => new(player, new LevelNumber(1));

        public bool Equals(TestSave? other) => other is not null && other.Player.Equals(Player) && other.Next.Equals(Next);

        public override bool Equals(object? obj) => Equals(obj as TestSave);

        public override int GetHashCode() => Player.GetHashCode() ^ Next.Value;
    }

    /// <summary>
    /// A save as text, three lines each ending with LF: the format line "covered-lot-greybox-save 1", the player
    /// ("tester K7Q2MX", or "owner A"), and "next 12". Read is strict: anything else, a code that does not parse or a level
    /// number below 1 or of more than four digits gives None, which the game treats as no save.
    /// </summary>
    public static class TestSaveText
    {
        private const string FormatLine = "covered-lot-greybox-save 1";
        private const string TesterKey = "tester ";
        private const string OwnerKey = "owner ";
        private const string NextKey = "next ";
        private const int MostNextDigits = 4;

        public static string Write(TestSave save) => string.Concat(FormatLine, "\n", PlayerLine(save.Player), "\n", NextKey, Number(save.Next.Value), "\n");

        public static Option<TestSave> Read(string text)
        {
            string[] lines = text.Split('\n');
            bool isThreeLines = lines.Length == 4 && lines[3].Length == 0;
            if (!isThreeLines || lines[0] != FormatLine)
            {
                return Option.None<TestSave>();
            }

            return PlayerOf(lines[1]).TryGet(out TestPlayer? player) && NextOf(lines[2]).TryGet(out LevelNumber next)
                ? Option.Some(new TestSave(player, next))
                : Option.None<TestSave>();
        }

        private static string PlayerLine(TestPlayer player) => player switch
        {
            TestPlayer.Tester tester => TesterKey + tester.Code.Text,
            TestPlayer.Owner owner => OwnerKey + owner.Form.ToString(),
            _ => throw new ArgumentOutOfRangeException(nameof(player), "A save has no line for this kind of player."),
        };

        private static Option<TestPlayer> PlayerOf(string line)
        {
            if (line.StartsWith(TesterKey, StringComparison.Ordinal))
            {
                string code = line.Substring(TesterKey.Length);
                return TesterCode.Parse(code).TryGet(out TesterCode? parsed) && parsed.Text == code
                    ? Option.Some<TestPlayer>(new TestPlayer.Tester(parsed))
                    : Option.None<TestPlayer>();
            }

            return line switch
            {
                OwnerKey + "A" => Option.Some<TestPlayer>(new TestPlayer.Owner(TestForm.A)),
                OwnerKey + "B" => Option.Some<TestPlayer>(new TestPlayer.Owner(TestForm.B)),
                _ => Option.None<TestPlayer>(),
            };
        }

        private static Option<LevelNumber> NextOf(string line)
        {
            if (!line.StartsWith(NextKey, StringComparison.Ordinal))
            {
                return Option.None<LevelNumber>();
            }

            string digits = line.Substring(NextKey.Length);
            bool isNumber = digits.Length > 0 && digits.Length <= MostNextDigits && IsDigits(digits) && digits[0] != '0';
            return isNumber
                ? Option.Some(new LevelNumber(int.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture)))
                : Option.None<LevelNumber>();
        }

        private static bool IsDigits(string text)
        {
            foreach (char character in text)
            {
                if (character < '0' || character > '9')
                {
                    return false;
                }
            }

            return true;
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Where the install keeps its save: a file on the phone in the game, memory in the tests.</summary>
    public interface ITestSaves
    {
        /// <summary>The save kept, or None when there is none or it does not read.</summary>
        Option<TestSave> Read();

        /// <summary>Keeps the save in place of the one before.</summary>
        void Write(TestSave save);
    }
}
