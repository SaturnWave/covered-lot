using System;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Randomness;

namespace CoveredLot.Core.Testing
{
    /// <summary>
    /// What the install keeps between launches (P12): who plays, the pack whose levels they play, and the number of the
    /// next level to play in it. The pack says what the number counts: a changed pack gets a new pack id (Q88), so a save of
    /// a pack the game no longer ships starts its player again from Level 1 of the shipped one. The save sits in the game's
    /// own files on the phone; a reinstall that does not bring them back starts again from the code screen, where the same
    /// code brings the same form back, from Level 1, and the analysis flags boards a tester plays again.
    /// </summary>
    public sealed class TestSave : IEquatable<TestSave>
    {
        public TestSave(TestPlayer player, PackId pack, LevelNumber next)
        {
            Player = player;
            Pack = pack;
            Next = next;
        }

        public TestPlayer Player { get; }

        /// <summary>The pack whose levels <see cref="Next"/> counts: the pack of the player's form when the save was written.</summary>
        public PackId Pack { get; }

        /// <summary>The next level the player plays: Level 1 at first, one past the last once every level is done.</summary>
        public LevelNumber Next { get; }

        /// <summary>Whether <see cref="Next"/> counts the levels of the pack the game ships for the player's form.</summary>
        public bool CountsTheShippedPack => Pack == TestForms.PackOf(Player.Form);

        /// <summary>The player's save at the level, in the pack the game ships for the player's form.</summary>
        public static TestSave Of(TestPlayer player, LevelNumber next) => new(player, TestForms.PackOf(player.Form), next);

        /// <summary>A new player's save: Level 1 of the shipped pack next.</summary>
        public static TestSave Start(TestPlayer player) => Of(player, new LevelNumber(1));

        public bool Equals(TestSave? other) =>
            other is not null && other.Player.Equals(Player) && other.Pack == Pack && other.Next.Equals(Next);

        public override bool Equals(object? obj) => Equals(obj as TestSave);

        public override int GetHashCode() => Player.GetHashCode() ^ Pack.GetHashCode() ^ Next.Value;
    }

    /// <summary>
    /// A save as text, four lines each ending with LF: the format line "covered-lot-greybox-save 1", the player
    /// ("tester K7Q2MU", or "owner A"), the pack ("pack greybox-jam-1-b") and "next 12". Read is strict: anything else, a
    /// code or pack id that does not parse, or a level number below 1 or of more than four digits gives None, which the
    /// game treats as no save.
    /// </summary>
    public static class TestSaveText
    {
        private const string FormatLine = "covered-lot-greybox-save 1";
        private const string TesterKey = "tester ";
        private const string OwnerKey = "owner ";
        private const string PackKey = "pack ";
        private const string NextKey = "next ";
        private const int Lines = 4;
        private const int MostNextDigits = 4;

        public static string Write(TestSave save) =>
            string.Concat(FormatLine, "\n", PlayerLine(save.Player), "\n", PackKey, save.Pack.Value, "\n", NextKey, Number(save.Next.Value), "\n");

        public static Option<TestSave> Read(string text)
        {
            // Lines each ending with LF split into one more part than there are lines, the last of them empty.
            string[] parts = text.Split('\n');
            bool isFourLines = parts.Length == Lines + 1 && parts[Lines].Length == 0;
            if (!isFourLines || parts[0] != FormatLine)
            {
                return Option.None<TestSave>();
            }

            return PlayerOf(parts[1]).TryGet(out TestPlayer? player) && PackOf(parts[2]).TryGet(out PackId pack) && NextOf(parts[3]).TryGet(out LevelNumber next)
                ? Option.Some(new TestSave(player, pack, next))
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

        private static Option<PackId> PackOf(string line) =>
            line.StartsWith(PackKey, StringComparison.Ordinal) ? PackId.Parse(line.Substring(PackKey.Length)) : Option.None<PackId>();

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
