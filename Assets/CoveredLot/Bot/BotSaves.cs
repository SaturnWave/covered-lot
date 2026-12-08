using System;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleMeta;
using SharedClient;

namespace CoveredLot.Bot
{
    /// <summary>Who the bot is when a leg starts: a fresh install, a tester who does not send play data, or the owner.</summary>
    internal enum BotStart
    {
        /// <summary>No save and no answer: the game starts on the first launch's code screen.</summary>
        FreshInstall,

        /// <summary>A tester of form B (code K7Q2MU) at Level 1 who answered "Play without sending".</summary>
        Tester,

        /// <summary>The owner on form A at Level 1, who answered "Play without sending".</summary>
        Owner,

        /// <summary>
        /// The tester at Level 5, Levels 1 to 4 won with three stars, the first game over, no gold and no free spare had:
        /// from here the onboarding's free spare comes on a near miss, two times at most.
        /// </summary>
        TesterAtLevelFive,

        /// <summary>
        /// The tester at Level 12, Levels 1 to 11 won with three stars, the first game over, both free spares had and
        /// <see cref="BotSaves.GoldAtLevelTwelve"/> gold: from here a fail screen sells the spare and the rewind for gold,
        /// and a rewarded ad joins them.
        /// </summary>
        TesterAtLevelTwelve,
    }

    /// <summary>
    /// The files a leg starts from, written into the leg's own folder as the game writes them: the save (TestSaveText) and
    /// the play data's answer (PlayDataConsentText). The folder must be new: the bot deletes no file, so it never touches
    /// what another leg, the install or the editor's own play left.
    /// </summary>
    internal static class BotSaves
    {
        /// <summary>The tester's code the bot plays under, which opens form B.</summary>
        public const string TesterCodeText = "K7Q2MU";

        /// <summary>The gold of the tester at Level 12: enough for every spare and rewind the offers leg buys.</summary>
        public const int GoldAtLevelTwelve = 1000;

        /// <summary>The moment the bot's answers carry: fixed, so a leg starts from the same files each run.</summary>
        private const long AnsweredAt = 1796000000;

        public static void Prepare(string folder, BotStart start)
        {
            if (Directory.Exists(folder))
            {
                throw new InvalidOperationException("The leg's folder " + folder + " is there already; a leg starts in a new folder.");
            }

            Directory.CreateDirectory(folder);
            switch (start)
            {
                case BotStart.FreshInstall:
                    return;
                case BotStart.Tester:
                    Write(folder, TestSave.Start(new TestPlayer.Tester(Tester())));
                    return;
                case BotStart.Owner:
                    Write(folder, TestSave.Start(new TestPlayer.Owner(TestForm.A)));
                    return;
                case BotStart.TesterAtLevelFive:
                    Write(folder, TesterPast(new LevelNumber(5), new Gold(0), freeSpares: 0));
                    return;
                case BotStart.TesterAtLevelTwelve:
                    Write(folder, TesterPast(new LevelNumber(12), new Gold(GoldAtLevelTwelve), Onboarding.FreeSpares));
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(start), start, "The bot starts a leg in no other way.");
            }
        }

        /// <summary>The save the leg's folder holds; None when it holds none or one the game cannot read.</summary>
        public static Option<TestSave> Read(string folder)
        {
            string path = Path.Combine(folder, FileTestSaves.FileName);
            return File.Exists(path) ? TestSaveText.Read(File.ReadAllText(path)) : Option.None<TestSave>();
        }

        public static TesterCode Tester() =>
            TesterCode.Parse(TesterCodeText).TryGet(out TesterCode? code) ? code : throw new InvalidOperationException(TesterCodeText + " is no tester code.");

        /// <summary>The tester's save at the level, every level before it won with three stars, so their first game is over.</summary>
        private static TestSave TesterPast(LevelNumber next, Gold gold, int freeSpares)
        {
            var tester = new TestPlayer.Tester(Tester());
            LevelStars stars = LevelStars.None;
            for (int level = 1; level < next.Value; level++)
            {
                stars = stars.Won(new LevelNumber(level), StarRating.Three);
            }

            return new TestSave(tester, TestForms.PackOf(tester.Form), next, gold, FirstGame.Completed, freeSpares, stars);
        }

        private static void Write(string folder, TestSave save)
        {
            File.WriteAllText(Path.Combine(folder, FileTestSaves.FileName), TestSaveText.Write(save));
            var answer = new PlayDataConsent.NotSending(PlayDataConsent.CurrentNotice, new UtcInstant(AnsweredAt));
            File.WriteAllText(Path.Combine(folder, PlayDataKeeper.ConsentFileName), PlayDataConsentText.Write(answer));
        }
    }
}
