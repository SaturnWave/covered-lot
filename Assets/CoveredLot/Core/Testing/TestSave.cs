using System;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleMeta;

namespace CoveredLot.Core.Testing
{
    /// <summary>
    /// What the install keeps between launches (P12): who plays, the pack whose levels they play, and the number of the
    /// next level to play in it; and the player's test gold, whether their first game is over (it ends at their first won
    /// level, Q97: no rewarded ad is offered before) and the free spares P10's onboarding has given them (P12 item 5). The
    /// pack says what the number counts: a changed pack gets a new pack id (Q88), so a save of a pack the game no longer
    /// ships starts its player again from Level 1 of the shipped one, with no gold. The save sits in the game's own files on
    /// the phone; a reinstall that does not bring them back starts again from the code screen, where the same code brings
    /// the same form back, from Level 1, and the analysis flags boards a tester plays again.
    /// </summary>
    public sealed class TestSave : IEquatable<TestSave>
    {
        /// <summary>A save with no gold, the first game under way and no free spare had: a new player's.</summary>
        public TestSave(TestPlayer player, PackId pack, LevelNumber next)
            : this(player, pack, next, new Gold(0), FirstGame.InProgress, freeSpares: 0)
        {
        }

        public TestSave(TestPlayer player, PackId pack, LevelNumber next, Gold gold, FirstGame firstGame, int freeSpares)
        {
            if (freeSpares < 0 || freeSpares > Onboarding.FreeSpares)
            {
                throw new ArgumentOutOfRangeException(nameof(freeSpares), freeSpares, "A player has 0 to 2 free spares.");
            }

            Player = player;
            Pack = pack;
            Next = next;
            Gold = gold;
            FirstGame = firstGame;
            FreeSpares = freeSpares;
        }

        public TestPlayer Player { get; }

        /// <summary>The pack whose levels <see cref="Next"/> counts: the pack of the player's form when the save was written.</summary>
        public PackId Pack { get; }

        /// <summary>The next level the player plays: Level 1 at first, one past the last once every level is done.</summary>
        public LevelNumber Next { get; }

        /// <summary>The player's test gold (TestGold): none at first.</summary>
        public Gold Gold { get; }

        /// <summary>Whether the player's first game is over: at their first won level (Q97).</summary>
        public FirstGame FirstGame { get; }

        /// <summary>The free spares P10's onboarding has given the player: 0 to 2 (<see cref="Onboarding.FreeSpares"/>).</summary>
        public int FreeSpares { get; }

        /// <summary>Whether <see cref="Next"/> counts the levels of the pack the game ships for the player's form.</summary>
        public bool CountsTheShippedPack => Pack == TestForms.PackOf(Player.Form);

        /// <summary>A new player's save at the level, in the pack the game ships for the player's form: no gold, the first game under way.</summary>
        public static TestSave Of(TestPlayer player, LevelNumber next) => new(player, TestForms.PackOf(player.Form), next);

        /// <summary>A new player's save: Level 1 of the shipped pack next.</summary>
        public static TestSave Start(TestPlayer player) => Of(player, new LevelNumber(1));

        /// <summary>This save for <paramref name="player"/> at <paramref name="next"/>, in the pack the game ships for their form, keeping the gold and the onboarding.</summary>
        public TestSave At(TestPlayer player, LevelNumber next) => new(player, TestForms.PackOf(player.Form), next, Gold, FirstGame, FreeSpares);

        /// <summary>This save with the player's gold at <paramref name="gold"/>.</summary>
        public TestSave WithGold(Gold gold) => new(Player, Pack, Next, gold, FirstGame, FreeSpares);

        /// <summary>This save with the player's first game over.</summary>
        public TestSave WithFirstGameOver() => new(Player, Pack, Next, Gold, FirstGame.Completed, FreeSpares);

        /// <summary>This save with one more free spare had.</summary>
        public TestSave WithFreeSpareHad() => new(Player, Pack, Next, Gold, FirstGame, FreeSpares + 1);

        public bool Equals(TestSave? other) =>
            other is not null && other.Player.Equals(Player) && other.Pack == Pack && other.Next.Equals(Next)
            && other.Gold == Gold && other.FirstGame == FirstGame && other.FreeSpares == FreeSpares;

        public override bool Equals(object? obj) => Equals(obj as TestSave);

        public override int GetHashCode() => Player.GetHashCode() ^ Pack.GetHashCode() ^ Next.Value ^ (Gold.Value << 8) ^ (FreeSpares << 4) ^ (int)FirstGame;
    }

    /// <summary>
    /// A save as text, lines each ending with LF: the format line "covered-lot-greybox-save 2", the player ("tester K7Q2MU",
    /// or "owner A"), the pack ("pack greybox-jam-1-b"), "next 12", "gold 230", "first-game completed" (or "first-game
    /// in-progress") and "free-spares 1". A save of format 1, kept before item 5, has only the first four lines and reads
    /// with no gold and no free spare had, its first game over once its next level is past the first (a level was won).
    /// Read is strict: anything else, a code or pack id that does not parse, a level number below 1 or of more than four
    /// digits, gold of more than seven digits or more than two free spares gives None, which the game treats as no save.
    /// </summary>
    public static class TestSaveText
    {
        private const string FormatLine = "covered-lot-greybox-save 2";
        private const string FormatOneLine = "covered-lot-greybox-save 1";
        private const string TesterKey = "tester ";
        private const string OwnerKey = "owner ";
        private const string PackKey = "pack ";
        private const string NextKey = "next ";
        private const string GoldKey = "gold ";
        private const string FirstGameKey = "first-game ";
        private const string FreeSparesKey = "free-spares ";
        private const string Completed = "completed";
        private const string InProgress = "in-progress";
        private const int FormatOneLines = 4;
        private const int Lines = 7;
        private const int MostNextDigits = 4;
        private const int MostGoldDigits = 7;

        public static string Write(TestSave save) =>
            string.Concat(
                FormatLine, "\n",
                PlayerLine(save.Player), "\n",
                PackKey, save.Pack.Value, "\n",
                NextKey, Number(save.Next.Value), "\n",
                GoldKey, Number(save.Gold.Value), "\n",
                FirstGameKey, FirstGameWord(save.FirstGame), "\n",
                FreeSparesKey, Number(save.FreeSpares), "\n");

        public static Option<TestSave> Read(string text)
        {
            // Lines each ending with LF split into one more part than there are lines, the last of them empty.
            string[] parts = text.Split('\n');
            bool isFormatOne = parts.Length == FormatOneLines + 1 && parts[FormatOneLines].Length == 0 && parts[0] == FormatOneLine;
            bool isFormatTwo = parts.Length == Lines + 1 && parts[Lines].Length == 0 && parts[0] == FormatLine;
            if (!(isFormatOne || isFormatTwo)
                || !PlayerOf(parts[1]).TryGet(out TestPlayer? player)
                || !PackOf(parts[2]).TryGet(out PackId pack)
                || !CountOf(parts[3], NextKey, MostNextDigits).TryGet(out int next)
                || next < 1)
            {
                return Option.None<TestSave>();
            }

            if (isFormatOne)
            {
                // Before item 5 the next level moved on only with a win, so a next level past the first means a level won.
                FirstGame keptBeforeGold = next > 1 ? FirstGame.Completed : FirstGame.InProgress;
                return Option.Some(new TestSave(player, pack, new LevelNumber(next), new Gold(0), keptBeforeGold, freeSpares: 0));
            }

            return CountOf(parts[4], GoldKey, MostGoldDigits).TryGet(out int gold)
                && FirstGameOf(parts[5]).TryGet(out FirstGame firstGame)
                && CountOf(parts[6], FreeSparesKey, mostDigits: 1).TryGet(out int freeSpares)
                && freeSpares <= Onboarding.FreeSpares
                ? Option.Some(new TestSave(player, pack, new LevelNumber(next), new Gold(gold), firstGame, freeSpares))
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

        /// <summary>
        /// The count on a line of the key, in plain digits, at most <paramref name="mostDigits"/>, with no leading zero but
        /// for 0 itself; None for anything else.
        /// </summary>
        private static Option<int> CountOf(string line, string key, int mostDigits)
        {
            if (!line.StartsWith(key, StringComparison.Ordinal))
            {
                return Option.None<int>();
            }

            string digits = line.Substring(key.Length);
            bool isCount = digits.Length > 0 && digits.Length <= mostDigits && IsDigits(digits) && (digits[0] != '0' || digits.Length == 1);
            return isCount
                ? Option.Some(int.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture))
                : Option.None<int>();
        }

        private static string FirstGameWord(FirstGame firstGame) => firstGame switch
        {
            FirstGame.Completed => Completed,
            FirstGame.InProgress => InProgress,
            _ => throw new ArgumentOutOfRangeException(nameof(firstGame), firstGame, "A save has no word for this first-game state."),
        };

        private static Option<FirstGame> FirstGameOf(string line) => line switch
        {
            FirstGameKey + Completed => Option.Some(FirstGame.Completed),
            FirstGameKey + InProgress => Option.Some(FirstGame.InProgress),
            _ => Option.None<FirstGame>(),
        };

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
