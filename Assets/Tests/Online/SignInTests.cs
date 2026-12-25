using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Online;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.TestTools;

namespace CoveredLot.Tests.Online
{
    /// <summary>
    /// The game's sign-in, end to end against production (Q171, design note section 3). It makes a player in production, so
    /// tools/cloud-play-test.sh runs it on demand and tools/check.sh never does; without the folder it shares with the
    /// script, it is ignored. A new anonymous player signs in and sends form A's Level 1 won along its par path, and the
    /// module accepts it with three stars, a best of three and a total of three. The player's id goes to the folder as soon
    /// as the player exists, so a run cut off halfway leaves a player the script can find and delete. After the test,
    /// whether it passed or not, the player's data goes the way the phone will delete it, the account last (Q115): its
    /// Cloud Save data through the module's DeleteMyData; its board score through the script, which stands in for P15's
    /// deletion and shows the Cloud Save data gone too; and its account with DeleteAccountAsync. A step that fails keeps
    /// the account, and the player file with it.
    /// </summary>
    [HostileCulture]
    public sealed class SignInTests
    {
        /// <summary>The variable that names the folder the test shares with tools/cloud-play-test.sh.</summary>
        private const string FolderVariable = "COVEREDLOT_ONLINE_TEST";

        /// <summary>The PlayerPrefs namespace of the test's sessions, apart from the game's own.</summary>
        private const string Profile = "online-test";

        /// <summary>The player's id, written once the player exists; the script removes it once all of the player is gone.</summary>
        private const string PlayerFile = "player.txt";

        /// <summary>The test's ask, once the player's Cloud Save data is gone, that the script purge the player's board score.</summary>
        private const string PurgeWantedFile = "board-purge-wanted";

        /// <summary>The script's answer: the player has no Cloud Save item and no board score left.</summary>
        private const string PurgedFile = "board-purged";

        /// <summary>The script's answer when it could not show both gone.</summary>
        private const string PurgeFailedFile = "board-purge-failed";

        /// <summary>What a file being written is called until it is whole, so the script never reads half of one.</summary>
        private const string PartExtension = ".part";

        /// <summary>Ten minutes: the editor's start of the services takes its time.</summary>
        private const int LongestRunMs = 600_000;

        /// <summary>How long the deletion waits for the script's answer.</summary>
        private static readonly TimeSpan LongestPurge = TimeSpan.FromMinutes(5);

        /// <summary>The folder the test shares with the script; empty when the variable names none.</summary>
        private string _folder = string.Empty;

        /// <summary>The player the test signed in, until its account is deleted.</summary>
        private CloudPlayer? _player;

        [UnityTest]
        [Timeout(LongestRunMs)]
        public IEnumerator A_new_player_signs_in_and_the_module_accepts_its_won_level()
        {
            _folder = Environment.GetEnvironmentVariable(FolderVariable) ?? string.Empty;
            if (_folder.Length == 0)
            {
                Assert.Ignore(FolderVariable + " names no folder: this test makes a player in production, so it runs only through tools/cloud-play-test.sh.");
            }

            ActionRecord<Exit> record = WonAlongItsParPath(LevelOne());

            CloudOutcome<CloudPlayer>? signIn = null;
            yield return CloudPlayer.SignInAsNewPlayer(GameModule.Tests, Profile, outcome => signIn = outcome);
            CloudPlayer player = ValueOf(signIn, "The sign-in");
            _player = player;
            WriteWhole(PlayerFile, player.Id + "\n");

            CloudOutcome<WinAnswer>? submitted = null;
            yield return player.SubmitWin(record, outcome => submitted = outcome);
            WinAnswer.Accepted accepted = Accepted(ValueOf(submitted, "SubmitWin"));
            Assert.That(accepted.Level, Is.EqualTo(record.Level.Level), "the level of the accepted win");
            Assert.That(accepted.Stars, Is.EqualTo(StarRating.Three), "the attempt's stars");
            Assert.That(accepted.LevelBest, Is.EqualTo(StarRating.Three), "the level's best stars");
            Assert.That(accepted.TotalStars, Is.EqualTo(3), "the total of the player's best stars, the test board's score");
        }

        /// <summary>
        /// Deletes the signed-in player's data, whether the test passed or not: the Cloud Save data, then, once the script
        /// shows it and the board score gone, the account. A step that fails fails the test and keeps the account.
        /// </summary>
        [UnityTearDown]
        public IEnumerator DeleteThePlayersDataAndLastItsAccount()
        {
            if (_player is null)
            {
                yield break;
            }

            CloudPlayer player = _player;
            _player = null;

            CloudOutcome? dataDeleted = null;
            yield return player.DeleteMyData(outcome => dataDeleted = outcome);
            AssertDone(dataDeleted, "DeleteMyData");

            WriteWhole(PurgeWantedFile, string.Empty);
            Stopwatch waited = Stopwatch.StartNew();
            yield return new WaitUntil(() => ExistsInFolder(PurgedFile) || ExistsInFolder(PurgeFailedFile) || waited.Elapsed > LongestPurge);
            Assert.That(ExistsInFolder(PurgedFile), Is.True,
                "tools/cloud-play-test.sh shows the player's Cloud Save data and board score gone, so the account may go");

            CloudOutcome? accountDeleted = null;
            yield return player.DeleteAccount(outcome => accountDeleted = outcome);
            AssertDone(accountDeleted, "DeleteAccountAsync");
        }

        /// <summary>Form A's Level 1, from the level texts the game ships.</summary>
        private static CatalogueEntry LevelOne() =>
            LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A) is CatalogueResult.Ready ready && ready.Entries.Count > 1
                ? ready.Entries[1]
                : throw new AssertionException("Form A's levels do not load from the game's level texts.");

        /// <summary>The record of a new session after a tap on each vehicle of the level's par path, which wins it.</summary>
        private static ActionRecord<Exit> WonAlongItsParPath(CatalogueEntry entry)
        {
            ReadOnlyArray<Exit> path = LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new AssertionException("The peak-par search finds no path through Level 1.");
            var session = new GameSession(entry);
            foreach (Exit exit in path)
            {
                _ = session.Tap(exit.Piece);
            }

            Assert.That(session.Outcome, Is.InstanceOf<Outcome.Won>(), "Level 1 after its par path");
            return session.Record.TryGet(out ActionRecord<Exit>? record)
                ? record
                : throw new AssertionException("Level 1's session makes no record.");
        }

        /// <summary>Writes the file under a passing name first, then gives it its own, so the script sees it whole or not at all.</summary>
        private void WriteWhole(string name, string text)
        {
            string part = Path.Combine(_folder, name + PartExtension);
            File.WriteAllText(part, text);
            File.Move(part, Path.Combine(_folder, name));
        }

        private bool ExistsInFolder(string name) => File.Exists(Path.Combine(_folder, name));

        private static T ValueOf<T>(CloudOutcome<T>? outcome, string step) => outcome switch
        {
            CloudOutcome<T>.Done done => done.Value,
            CloudOutcome<T>.Failed failed => throw new AssertionException(step + " failed: " + failed.Reason),
            _ => throw new AssertionException(step + " reported no outcome."),
        };

        private static void AssertDone(CloudOutcome? outcome, string step)
        {
            switch (outcome)
            {
                case CloudOutcome.Done:
                    return;
                case CloudOutcome.Failed failed:
                    throw new AssertionException(step + " failed: " + failed.Reason);
                default:
                    throw new AssertionException(step + " reported no outcome.");
            }
        }

        private static WinAnswer.Accepted Accepted(WinAnswer answer) => answer switch
        {
            WinAnswer.Accepted accepted => accepted,
            WinAnswer.Refused refused => throw new AssertionException("SubmitWin refused the win as " + WinAnswerJson.NameOf(refused.Reason) + "."),
            _ => throw new AssertionException("SubmitWin's answer is neither accepted nor refused."),
        };
    }
}
