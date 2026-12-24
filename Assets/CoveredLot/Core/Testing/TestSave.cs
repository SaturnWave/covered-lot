using System;
using System.Globalization;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleMeta;

namespace CoveredLot.Core.Testing
{
    /// <summary>
    /// What the install keeps between launches (P12): who plays, the pack whose levels they play, and the number of the
    /// next level to play in it; and the player's test gold, whether their first game is over (it ends at their first
    /// won level, Q97: no rewarded ad is offered before) and the free spares P10's onboarding has given them (P12 item
    /// 5); and the stars of each level of the pack they have won, the most of its wins (item 5's win screen); and the
    /// player's settings (item 11, Q169). The pack says what the numbers count: a changed pack gets a new pack id (Q88),
    /// so a save of a pack the game no longer ships starts its player again from Level 1 of the shipped one, with no
    /// gold and no stars, and with the settings they had. The save sits in the game's own files on the phone; a
    /// reinstall that does not bring them back starts again from the code screen, where the same code brings the same
    /// form back, from Level 1, and the analysis flags boards a tester plays again.
    /// </summary>
    public sealed class TestSave : IEquatable<TestSave>
    {
        /// <summary>A save with no gold, the first game under way and no free spare had: a new player's.</summary>
        public TestSave(TestPlayer player, PackId pack, LevelNumber next)
            : this(player, pack, next, new Gold(0), FirstGame.InProgress, freeSpares: 0)
        {
        }

        /// <summary>A save with no level won yet.</summary>
        public TestSave(TestPlayer player, PackId pack, LevelNumber next, Gold gold, FirstGame firstGame, int freeSpares)
            : this(player, pack, next, gold, firstGame, freeSpares, LevelStars.None)
        {
        }

        /// <summary>A save with the default settings.</summary>
        public TestSave(TestPlayer player, PackId pack, LevelNumber next, Gold gold, FirstGame firstGame, int freeSpares, LevelStars stars)
            : this(player, pack, next, gold, firstGame, freeSpares, stars, PlaySettings.Default)
        {
        }

        public TestSave(TestPlayer player, PackId pack, LevelNumber next, Gold gold, FirstGame firstGame, int freeSpares, LevelStars stars, PlaySettings settings)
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
            Stars = stars;
            Settings = settings.WithoutThePhone();
        }

        public TestPlayer Player { get; }

        /// <summary>The pack whose levels <see cref="Next"/> counts: the player's when the save was written.</summary>
        public PackId Pack { get; }

        /// <summary>The next level the player plays: Level 1 at first, one past the last once every level is done.</summary>
        public LevelNumber Next { get; }

        /// <summary>The player's test gold (TestGold): none at first.</summary>
        public Gold Gold { get; }

        /// <summary>Whether the player's first game is over: at their first won level (Q97).</summary>
        public FirstGame FirstGame { get; }

        /// <summary>The free spares P10's onboarding has given the player: 0 to 2 (<see cref="Onboarding.FreeSpares"/>).</summary>
        public int FreeSpares { get; }

        /// <summary>The stars of each level of <see cref="Pack"/> the player has won, the most of its wins: none at first.</summary>
        public LevelStars Stars { get; }

        /// <summary>The player's settings (item 11): the defaults at first, and nothing of what their phone is set to.</summary>
        public PlaySettings Settings { get; }

        /// <summary>Whether <see cref="Next"/> counts the levels of the pack the game ships for the player.</summary>
        public bool CountsTheShippedPack => Pack == ShippedPacks.IdOf(Player.Pack);

        /// <summary>A new player's save at the level, in the pack the game ships for the player: no gold, the first game under way.</summary>
        public static TestSave Of(TestPlayer player, LevelNumber next) => new(player, ShippedPacks.IdOf(player.Pack), next);

        /// <summary>A new player's save: Level 1 of the shipped pack next.</summary>
        public static TestSave Start(TestPlayer player) => Of(player, new LevelNumber(1));

        /// <summary>
        /// This save for <paramref name="player"/> at <paramref name="next"/>, in the pack the game ships for them,
        /// keeping the gold, the onboarding and the settings, and the stars while the pack stays the same: they count its
        /// levels.
        /// </summary>
        public TestSave At(TestPlayer player, LevelNumber next)
        {
            PackId pack = ShippedPacks.IdOf(player.Pack);
            return new(player, pack, next, Gold, FirstGame, FreeSpares, pack == Pack ? Stars : LevelStars.None, Settings);
        }

        /// <summary>This save with the player's gold at <paramref name="gold"/>.</summary>
        public TestSave WithGold(Gold gold) => new(Player, Pack, Next, gold, FirstGame, FreeSpares, Stars, Settings);

        /// <summary>This save with the player's first game over.</summary>
        public TestSave WithFirstGameOver() => new(Player, Pack, Next, Gold, FirstGame.Completed, FreeSpares, Stars, Settings);

        /// <summary>This save with one more free spare had.</summary>
        public TestSave WithFreeSpareHad() => new(Player, Pack, Next, Gold, FirstGame, FreeSpares + 1, Stars, Settings);

        /// <summary>This save with a win of the level that earned <paramref name="rating"/>: the level keeps the most stars of its wins.</summary>
        public TestSave WithLevelWon(LevelNumber level, StarRating rating) => new(Player, Pack, Next, Gold, FirstGame, FreeSpares, Stars.Won(level, rating), Settings);

        /// <summary>This save with the player's settings at <paramref name="settings"/>.</summary>
        public TestSave WithSettings(PlaySettings settings) => new(Player, Pack, Next, Gold, FirstGame, FreeSpares, Stars, settings);

        public bool Equals(TestSave? other) =>
            other is not null && other.Player.Equals(Player) && other.Pack == Pack && other.Next.Equals(Next)
            && other.Gold == Gold && other.FirstGame == FirstGame && other.FreeSpares == FreeSpares && other.Stars.Equals(Stars)
            && other.Settings.Equals(Settings);

        public override bool Equals(object? obj) => Equals(obj as TestSave);

        public override int GetHashCode() =>
            Player.GetHashCode() ^ Pack.GetHashCode() ^ Next.Value ^ (Gold.Value << 8) ^ (FreeSpares << 4) ^ (int)FirstGame ^ (Stars.GetHashCode() << 12)
            ^ (Settings.GetHashCode() << 20);
    }

    /// <summary>
    /// A save as text, lines each ending with LF: the format line "covered-lot-greybox-save 5", the player ("tester
    /// K7Q2MU", or "owner A", "owner B" or "owner campaign"), the pack ("pack greybox-jam-1-b"), "next 12", "gold 230", "first-game completed" (or
    /// "first-game in-progress"), "free-spares 1", the stars ("stars 32013": a digit for each level from Level 1 to the
    /// highest won, its stars, or 0 for a level not won, or "stars 0" when none is), and the settings: "slide-by drag"
    /// (or "slide-by tap"), "motion-speed 100" (the percent), "motion phone" (as the phone is set, or "motion full" or
    /// "motion reduced" once the player has chosen), "sound on" (or "sound off") and "music on" (or "music off"). A save of
    /// format 4, kept before the game had sounds, has the first eleven lines and reads with both on, as the closed test's
    /// first release wrote it; its "motion full", which it wrote for a player who had never chosen too, reads as no choice,
    /// and it knows no "motion phone"; one of format 3, kept before item 11's
    /// settings, has the first eight and reads with the default settings; one of format 2, kept before item 5's win
    /// screen, has the first seven and reads with no stars as well; one of format 1, kept before item 5, has only the
    /// first four and reads with no gold and no free spare had too, its first game over once its next level is past the
    /// first (a level was won). Read is strict: anything else, a code or pack id that does not parse, a level number
    /// below 1 or of more than four digits, gold of more than seven digits, more than two free spares, stars with a
    /// digit above 3, a last digit 0 after others, or more digits than a level number reaches, or a motion speed the
    /// slider does not have, gives None, which the game treats as no save.
    /// </summary>
    public static class TestSaveText
    {
        private const string FormatLine = "covered-lot-greybox-save 5";
        private const string FormatFourLine = "covered-lot-greybox-save 4";
        private const string FormatThreeLine = "covered-lot-greybox-save 3";
        private const string FormatTwoLine = "covered-lot-greybox-save 2";
        private const string FormatOneLine = "covered-lot-greybox-save 1";
        private const string TesterKey = "tester ";
        private const string OwnerKey = "owner ";
        private const string PackKey = "pack ";
        private const string NextKey = "next ";
        private const string GoldKey = "gold ";
        private const string FirstGameKey = "first-game ";
        private const string FreeSparesKey = "free-spares ";
        private const string StarsKey = "stars ";
        private const string SlideByKey = "slide-by ";
        private const string MotionSpeedKey = "motion-speed ";
        private const string MotionKey = "motion ";
        private const string SoundKey = "sound ";
        private const string MusicKey = "music ";
        private const string Completed = "completed";
        private const string InProgress = "in-progress";
        private const string Drag = "drag";
        private const string Tap = "tap";
        private const string AsThePhone = "phone";
        private const string Full = "full";
        private const string Reduced = "reduced";
        private const string Off = "off";
        private const string On = "on";
        private const int FormatOneLines = 4;
        private const int FormatTwoLines = 7;
        private const int FormatThreeLines = 8;
        private const int FormatFourLines = 11;
        private const int Lines = 13;

        /// <summary>The stars line's place: format 3 adds it after format 2's lines.</summary>
        private const int StarsLine = FormatTwoLines;

        /// <summary>The settings' first line's place: format 4 adds the settings after format 3's lines.</summary>
        private const int SettingsLine = FormatThreeLines;

        /// <summary>The effects' line's place, with the music's after it: format 5 adds both after format 4's lines.</summary>
        private const int SoundLine = FormatFourLines;
        private const int MostNextDigits = 4;
        private const int MostPercentDigits = 3;
        private const int MostGoldDigits = 7;
        private const int MostLevels = 9999;

        public static string Write(TestSave save) =>
            string.Concat(
                FormatLine, "\n",
                PlayerLine(save.Player), "\n",
                PackKey, save.Pack.Value, "\n",
                NextKey, Number(save.Next.Value), "\n",
                GoldKey, Number(save.Gold.Value), "\n",
                FirstGameKey, FirstGameWord(save.FirstGame), "\n",
                FreeSparesKey, Number(save.FreeSpares), "\n",
                StarsKey, StarsWord(save.Stars), "\n",
                SlideByKey, SlideByWord(save.Settings.SlideBy), "\n",
                MotionSpeedKey, Number(save.Settings.Speed.Percent), "\n",
                MotionKey, MotionWord(save.Settings.ChosenMotion), "\n",
                SoundKey, save.Settings.Sound == SoundSwitch.On ? On : Off, "\n",
                MusicKey, save.Settings.Music == MusicSwitch.On ? On : Off, "\n");

        public static Option<TestSave> Read(string text)
        {
            string[] parts = text.Split('\n');
            if (!FormatOf(parts).TryGet(out SaveFormat format)
                || !PlayerOf(parts[1]).TryGet(out TestPlayer? player)
                || !PackOf(parts[2]).TryGet(out PackId pack)
                || !CountOf(parts[3], NextKey, MostNextDigits).TryGet(out int next)
                || next < 1)
            {
                return Option.None<TestSave>();
            }

            if (format == SaveFormat.One)
            {
                // Before item 5 the next level moved on only with a win, so a next level past the first means a level won.
                FirstGame keptBeforeGold = next > 1 ? FirstGame.Completed : FirstGame.InProgress;
                return Option.Some(new TestSave(player, pack, new LevelNumber(next), new Gold(0), keptBeforeGold, freeSpares: 0));
            }

            return CountOf(parts[4], GoldKey, MostGoldDigits).TryGet(out int gold)
                && FirstGameOf(parts[5]).TryGet(out FirstGame firstGame)
                && CountOf(parts[6], FreeSparesKey, mostDigits: 1).TryGet(out int freeSpares)
                && freeSpares <= Onboarding.FreeSpares
                && (format == SaveFormat.Two ? Option.Some(LevelStars.None) : StarsOf(parts[StarsLine])).TryGet(out LevelStars? stars)
                && SettingsOf(parts, format).TryGet(out PlaySettings? settings)
                ? Option.Some(new TestSave(player, pack, new LevelNumber(next), new Gold(gold), firstGame, freeSpares, stars, settings))
                : Option.None<TestSave>();
        }

        /// <summary>
        /// The save's format, by its first line and its count of lines: lines each ending with LF split the text into
        /// one more part than there are lines, the last of them empty. None for any other text.
        /// </summary>
        private static Option<SaveFormat> FormatOf(string[] parts)
        {
            int lines = parts.Length - 1;
            if (lines < 1 || parts[lines].Length != 0)
            {
                return Option.None<SaveFormat>();
            }

            return (parts[0], lines) switch
            {
                (FormatOneLine, FormatOneLines) => Option.Some(SaveFormat.One),
                (FormatTwoLine, FormatTwoLines) => Option.Some(SaveFormat.Two),
                (FormatThreeLine, FormatThreeLines) => Option.Some(SaveFormat.Three),
                (FormatFourLine, FormatFourLines) => Option.Some(SaveFormat.Four),
                (FormatLine, Lines) => Option.Some(SaveFormat.Five),
                _ => Option.None<SaveFormat>(),
            };
        }

        private static string PlayerLine(TestPlayer player) => player switch
        {
            TestPlayer.Tester tester => TesterKey + tester.Code.Text,
            TestPlayer.Owner owner => OwnerKey + PackWord(owner.Pack),
            _ => throw new ArgumentOutOfRangeException(nameof(player), "A save has no line for this kind of player."),
        };

        private static string PackWord(ShippedPack pack) => pack switch
        {
            ShippedPack.FormA => "A",
            ShippedPack.FormB => "B",
            ShippedPack.Campaign => "campaign",
            _ => throw new ArgumentOutOfRangeException(nameof(pack), pack, "A save has no word for this pack."),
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

            foreach (ShippedPack pack in ShippedPacks.All)
            {
                if (line == OwnerKey + PackWord(pack))
                {
                    return Option.Some<TestPlayer>(new TestPlayer.Owner(pack));
                }
            }

            return Option.None<TestPlayer>();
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

        /// <summary>
        /// The settings on the lines after the stars, each line one the save writes, or None; the defaults for those that a
        /// save of this format was kept without.
        /// </summary>
        private static Option<PlaySettings> SettingsOf(string[] parts, SaveFormat format)
        {
            if (format < SaveFormat.Four)
            {
                return Option.Some(PlaySettings.Default);
            }

            if (!SlideByOf(parts[SettingsLine]).TryGet(out SlideBy slideBy)
                || !CountOf(parts[SettingsLine + 1], MotionSpeedKey, MostPercentDigits).TryGet(out int percent)
                || !MotionSpeed.FromPercent(percent).TryGet(out MotionSpeed speed)
                || !WithMotionOf(parts[SettingsLine + 2], format, PlaySettings.Default.WithSlideBy(slideBy).WithSpeed(speed)).TryGet(out PlaySettings? beforeSounds))
            {
                return Option.None<PlaySettings>();
            }

            if (format == SaveFormat.Four)
            {
                return Option.Some(beforeSounds);
            }

            return IsOn(parts[SoundLine], SoundKey).TryGet(out bool sounds) && IsOn(parts[SoundLine + 1], MusicKey).TryGet(out bool plays)
                ? Option.Some(beforeSounds.WithSound(sounds ? SoundSwitch.On : SoundSwitch.Off).WithMusic(plays ? MusicSwitch.On : MusicSwitch.Off))
                : Option.None<PlaySettings>();
        }

        /// <summary>Whether a switch's line says on; None unless it says on or off after this key.</summary>
        private static Option<bool> IsOn(string line, string key) =>
            line == key + On ? Option.Some(true) : line == key + Off ? Option.Some(false) : Option.None<bool>();

        private static string SlideByWord(SlideBy slideBy) => slideBy switch
        {
            SlideBy.Drag => Drag,
            SlideBy.Tap => Tap,
            _ => throw new ArgumentOutOfRangeException(nameof(slideBy), slideBy, "A save has no word for this way of sending a piece out."),
        };

        private static Option<SlideBy> SlideByOf(string line) => line switch
        {
            SlideByKey + Drag => Option.Some(SlideBy.Drag),
            SlideByKey + Tap => Option.Some(SlideBy.Tap),
            _ => Option.None<SlideBy>(),
        };

        /// <summary>The motion the player chose, or that it is as their phone is set while they have chosen none.</summary>
        private static string MotionWord(Option<Motion> chosen)
        {
            if (!chosen.TryGet(out Motion motion))
            {
                return AsThePhone;
            }

            return motion switch
            {
                Motion.Full => Full,
                Motion.Reduced => Reduced,
                _ => throw new ArgumentOutOfRangeException(nameof(chosen), motion, "A save has no word for this motion."),
            };
        }

        /// <summary>
        /// The settings with the motion that the line of a save of this format says the player chose, if any; None for a line
        /// no save of the format writes. Format 4 wrote full motion for a player who had never chosen too, so there it is no
        /// choice.
        /// </summary>
        private static Option<PlaySettings> WithMotionOf(string line, SaveFormat format, PlaySettings settings) => (line, format) switch
        {
            (MotionKey + Reduced, _) => Option.Some(settings.WithMotion(Motion.Reduced)),
            (MotionKey + Full, SaveFormat.Four) => Option.Some(settings),
            (MotionKey + Full, _) => Option.Some(settings.WithMotion(Motion.Full)),
            (MotionKey + AsThePhone, SaveFormat.Five) => Option.Some(settings),
            _ => Option.None<PlaySettings>(),
        };

        /// <summary>The stars' digits: one for each level from Level 1 to the highest won, its stars or 0; "0" when none is.</summary>
        private static string StarsWord(LevelStars stars)
        {
            if (!stars.HighestWon.TryGet(out LevelNumber highest))
            {
                return "0";
            }

            var digits = new char[highest.Value];
            for (int level = 1; level <= highest.Value; level++)
            {
                digits[level - 1] = stars.Of(new LevelNumber(level)).TryGet(out StarRating rating) ? (char)('0' + (int)rating) : '0';
            }

            return new string(digits);
        }

        /// <summary>
        /// The stars on a stars line: a digit for each level, at most one for each level a level number reaches, which
        /// LevelStars keeps when each is 0 to 3 and the last is not 0, or "0" alone, which is no level won; None for
        /// anything else.
        /// </summary>
        private static Option<LevelStars> StarsOf(string line)
        {
            if (!line.StartsWith(StarsKey, StringComparison.Ordinal))
            {
                return Option.None<LevelStars>();
            }

            string digits = line.Substring(StarsKey.Length);
            if (digits == "0")
            {
                return Option.Some(LevelStars.None);
            }

            if (digits.Length > MostLevels)
            {
                return Option.None<LevelStars>();
            }

            var stars = new byte[digits.Length];
            for (int index = 0; index < digits.Length; index++)
            {
                char digit = digits[index];
                if (digit < '0' || digit > '9')
                {
                    return Option.None<LevelStars>();
                }

                stars[index] = (byte)(digit - '0');
            }

            return LevelStars.Kept(stars);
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

        /// <summary>
        /// The formats a save reads in: the first four lines; with the gold, the first game and the free spares (P12
        /// item 5); with the stars (P12 item 5's win screen); and with the settings (P12 item 11).
        /// </summary>
        private enum SaveFormat
        {
            One,
            Two,
            Three,
            Four,
            Five,
        }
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
