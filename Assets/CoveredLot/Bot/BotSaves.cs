using System;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Lives;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleMeta;
using SharedClient;

namespace CoveredLot.Bot
{
    /// <summary>
    /// Who the bot is when a leg starts: a fresh install, the run's tester (<see cref="BotRunSettings.Form"/>), who does not
    /// send play data or who does, or the owner.
    /// </summary>
    internal enum BotStart
    {
        /// <summary>No save and no answer: the game starts on the first launch's code screen.</summary>
        FreshInstall,

        /// <summary>The run's tester at Level 1, who answered "Play without sending".</summary>
        Tester,

        /// <summary>The owner on form A at Level 1, who answered "Play without sending".</summary>
        Owner,

        /// <summary>
        /// The tester at Level 5, Levels 1 to 4 won with three stars, the first game over, no gold and no free spare had:
        /// from here the onboarding's free spare comes on a near miss, two times at most.
        /// </summary>
        TesterAtLevelFive,

        /// <summary>
        /// The tester at Level 5 as <see cref="TesterAtLevelFive"/>, who answered "Send my play data": the survey asks them
        /// whose fault a fail was, and their play is logged to the outbox in the leg's own folder, which nothing sends.
        /// </summary>
        SendingTesterAtLevelFive,

        /// <summary>
        /// The tester at Level 12, Levels 1 to 11 won with three stars, the first game over, both free spares had and
        /// <see cref="BotSaves.GoldAtLevelTwelve"/> gold: from here a fail screen sells the spare and the rewind for gold,
        /// and a rewarded ad joins them.
        /// </summary>
        TesterAtLevelTwelve,

        /// <summary>
        /// The owner on form A at Level 21, Levels 1 to 20 won with three stars, so that their lives count (Q102), the first
        /// game over and no gold; they hold <see cref="BotSaves.LivesAtLevelTwentyOne"/> lives, with the next a while away.
        /// </summary>
        OwnerAtLevelTwentyOne,
    }

    /// <summary>
    /// The files a leg starts from, but for a fresh install's, which has none: the save, the play data's answer, and the
    /// book of the player's lives, which a player who holds them all needs none of.
    /// </summary>
    internal sealed class LegFiles
    {
        public LegFiles(TestSave save, PlayDataConsent answer)
            : this(save, answer, LifeCounter.Most)
        {
        }

        public LegFiles(TestSave save, PlayDataConsent answer, int lives)
        {
            Save = save;
            Answer = answer;
            Lives = lives;
        }

        public TestSave Save { get; }

        public PlayDataConsent Answer { get; }

        /// <summary>The lives the player holds.</summary>
        public int Lives { get; }
    }

    /// <summary>
    /// The files a leg starts from, written into the leg's own folder as the game writes them: the save (TestSaveText), the
    /// play data's answer (PlayDataConsentText) and the lives' book (<see cref="BotLives"/>). The folder must be new: the
    /// bot deletes no file, so it never touches what another leg, the install or the editor's own play left.
    /// </summary>
    internal static class BotSaves
    {
        /// <summary>The code of form A's tester: its first character, 2, is in place 0 of the alphabet, an even place.</summary>
        private const string FormATesterText = "23456B";

        /// <summary>The code of form B's tester: its first character, K, is in place 17 of the alphabet, an odd place.</summary>
        private const string FormBTesterText = "K7Q2MU";

        /// <summary>The gold of the tester at Level 12: enough for every spare and rewind the offers leg buys.</summary>
        public const int GoldAtLevelTwelve = 1000;

        /// <summary>The lives of the owner at Level 21: two fails take them all.</summary>
        public const int LivesAtLevelTwentyOne = 2;

        /// <summary>The moment the bot's answers carry: fixed, so a leg starts from the same files each run.</summary>
        private const long AnsweredAt = 1796000000;

        /// <summary>The play data's answer "Play without sending", as the bot gives it.</summary>
        private static readonly PlayDataConsent WithoutSending = new PlayDataConsent.NotSending(PlayDataConsent.CurrentNotice, new UtcInstant(AnsweredAt));

        /// <summary>The play data's answer "Send my play data", as the bot gives it.</summary>
        private static readonly PlayDataConsent Sending = new PlayDataConsent.Sending(PlayDataConsent.CurrentNotice, new UtcInstant(AnsweredAt));

        /// <summary>
        /// The tester of the form, the one the bot plays when the run names that form: the code it types at a first launch,
        /// and the player of the saves its other tester legs start from. Form B's, K7Q2MU, is the one the bot played before
        /// a run could name a form; form A's is 23456B.
        /// </summary>
        public static TesterCode TesterOf(TestForm form) => form switch
        {
            TestForm.A => Parsed(FormATesterText),
            TestForm.B => Parsed(FormBTesterText),
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The greybox test has no other form."),
        };

        /// <summary>The files of the start, with the run's tester; None for a fresh install.</summary>
        public static Option<LegFiles> FilesOf(BotStart start, TesterCode tester) => start switch
        {
            BotStart.FreshInstall => Option.None<LegFiles>(),
            BotStart.Tester => Files(TestSave.Start(new TestPlayer.Tester(tester)), WithoutSending),
            BotStart.Owner => Files(TestSave.Start(new TestPlayer.Owner(TestForm.A)), WithoutSending),
            BotStart.TesterAtLevelFive => Files(TesterPast(tester, new LevelNumber(5), new Gold(0), freeSpares: 0), WithoutSending),
            BotStart.SendingTesterAtLevelFive => Files(TesterPast(tester, new LevelNumber(5), new Gold(0), freeSpares: 0), Sending),
            BotStart.TesterAtLevelTwelve => Files(TesterPast(tester, new LevelNumber(12), new Gold(GoldAtLevelTwelve), Onboarding.FreeSpares), WithoutSending),
            BotStart.OwnerAtLevelTwentyOne => Option.Some(new LegFiles(OwnerPast(new LevelNumber(21)), WithoutSending, LivesAtLevelTwentyOne)),
            _ => throw new ArgumentOutOfRangeException(nameof(start), start, "The bot starts a leg in no other way."),
        };

        /// <summary>
        /// The files of the tester who sends play data, at the level: at Level 1 a new tester's save; past it, every level
        /// before won with three stars, the first game over and no gold, with both free spares had once the onboarding's
        /// levels are behind.
        /// </summary>
        public static LegFiles SendingTesterAt(TesterCode tester, LevelNumber level)
        {
            if (level.Value == 1)
            {
                return new LegFiles(TestSave.Start(new TestPlayer.Tester(tester)), Sending);
            }

            int freeSpares = level.Value >= Onboarding.FirstOfferLevel.Value ? Onboarding.FreeSpares : 0;
            return new LegFiles(TesterPast(tester, level, new Gold(0), freeSpares), Sending);
        }

        /// <summary>Makes the leg's new folder and writes the files into it; a fresh install's folder stays empty.</summary>
        public static void Prepare(string folder, Option<LegFiles> files)
        {
            if (Directory.Exists(folder))
            {
                throw new InvalidOperationException("The leg's folder " + folder + " is there already; a leg starts in a new folder.");
            }

            Directory.CreateDirectory(folder);
            if (files.TryGet(out LegFiles? written))
            {
                File.WriteAllText(Path.Combine(folder, FileTestSaves.FileName), TestSaveText.Write(written.Save));
                File.WriteAllText(Path.Combine(folder, PlayDataKeeper.ConsentFileName), PlayDataConsentText.Write(written.Answer));
                BotLives.Lose(folder, LifeCounter.Most - written.Lives);
            }
        }

        /// <summary>The save the leg's folder holds; None when it holds none or one the game cannot read.</summary>
        public static Option<TestSave> Read(string folder)
        {
            string path = Path.Combine(folder, FileTestSaves.FileName);
            return File.Exists(path) ? TestSaveText.Read(File.ReadAllText(path)) : Option.None<TestSave>();
        }

        /// <summary>The play data's answer the leg's folder holds; None when it holds none or one the game cannot read.</summary>
        public static Option<PlayDataConsent> AnswerIn(string folder)
        {
            string path = Path.Combine(folder, PlayDataKeeper.ConsentFileName);
            return File.Exists(path) ? PlayDataConsentText.Read(File.ReadAllText(path)) : Option.None<PlayDataConsent>();
        }

        private static TesterCode Parsed(string text) =>
            TesterCode.Parse(text).TryGet(out TesterCode? code) ? code : throw new InvalidOperationException(text + " is no tester code.");

        private static Option<LegFiles> Files(TestSave save, PlayDataConsent answer) => Option.Some(new LegFiles(save, answer));

        /// <summary>The tester's save at the level, every level before it won with three stars, so their first game is over.</summary>
        private static TestSave TesterPast(TesterCode code, LevelNumber next, Gold gold, int freeSpares)
        {
            var tester = new TestPlayer.Tester(code);
            LevelStars stars = LevelStars.None;
            for (int level = 1; level < next.Value; level++)
            {
                stars = stars.Won(new LevelNumber(level), StarRating.Three);
            }

            return new TestSave(tester, TestForms.PackOf(tester.Form), next, gold, FirstGame.Completed, freeSpares, stars);
        }

        /// <summary>The owner's save on form A, every level before this one won with three stars, so their first game is over.</summary>
        private static TestSave OwnerPast(LevelNumber next)
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithFirstGameOver();
            for (int level = 1; level < next.Value; level++)
            {
                save = save.WithLevelWon(new LevelNumber(level), StarRating.Three);
            }

            return save;
        }
    }
}
