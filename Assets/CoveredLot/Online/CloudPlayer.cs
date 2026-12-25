using System;
using System.Collections;
using System.Globalization;
using System.Threading.Tasks;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using SharedClient;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

namespace CoveredLot.Online
{
    /// <summary>
    /// The game's player on Unity Cloud (Q171): an anonymous account in the project's one environment, production (U30),
    /// signed in through Unity's Authentication package with Targeting off, so signing in sends no device attributes. The
    /// player calls the game's Cloud Code module with its own token (<see cref="CloudModule"/>), and deletes its own data and its
    /// account as the phone will. The Daily Lot, the league and the duels sign in the installation's player
    /// (<see cref="SignIn"/>, through <see cref="InstallationPlayer"/>), whom the link with their Google Play Games signs in too
    /// (<see cref="CloudLink"/>); the sign-in test, which runs on demand, signs in new ones. Each call is a coroutine that
    /// reports its outcome once, when it ends; the player's token is read when a request is made and is never kept or logged.
    /// </summary>
    public sealed class CloudPlayer
    {
        /// <summary>The project's one environment (U30).</summary>
        private const string Environment = "production";

        /// <summary>The profile the installation's player is kept in: Unity's own default, which a game that names none uses.</summary>
        private const string InstallationProfile = "default";

        /// <summary>How long Unity's own services may take, to start, to sign a player in or to delete an account, before the game stops waiting for them.</summary>
        private const float ServiceSeconds = 30f;

        private readonly CloudModule _module;

        private CloudPlayer(GameModule module, string id)
        {
            _module = new CloudModule(module, TokenNow);
            Id = id;
        }

        /// <summary>The account's id, which names the player's data in every service.</summary>
        public string Id { get; }

        /// <summary>What to do with the server's clock, as each answer's Date header gives it, to the second. Nothing by default.</summary>
        public Action<UtcInstant> ServerClockRead
        {
            get => _module.ServerClockRead;
            set => _module.ServerClockRead = value;
        }

        /// <summary>What to do when an answer says that the server no longer has what this version of the game asks for. Nothing by default.</summary>
        public Action GameIsTooOld
        {
            get => _module.GameIsTooOld;
            set => _module.GameIsTooOld = value;
        }

        /// <summary>Whether this player is the one signed in, with a sign-in that still holds.</summary>
        public bool IsAuthorized
        {
            get
            {
                IAuthenticationService authentication = AuthenticationService.Instance;
                return authentication.IsAuthorized && string.Equals(authentication.PlayerId, Id, StringComparison.Ordinal);
            }
        }

        /// <summary>The token of whoever Unity's package has signed in, as it is now; None while that is nobody.</summary>
        private static Option<string> TokenNow()
        {
            IAuthenticationService authentication = AuthenticationService.Instance;
            return authentication.IsAuthorized ? Option.Some(authentication.AccessToken) : Option.None<string>();
        }

        /// <summary>
        /// Signs in the installation's player, keeping its session (Q114): every sign-in signs the same account in again
        /// (<see cref="SignInIfKnown"/>), and one that finds no account, the first or the one after the account was deleted,
        /// makes the anonymous account, so that a sign-in that is done always has its player. It fails once it has taken 30
        /// seconds; Unity's task goes on, and a later sign-in finds what it did.
        /// </summary>
        /// <param name="module">The module that the player's calls go to, here as in the other sign-ins.</param>
        /// <param name="report">Hears the outcome, once.</param>
        public static IEnumerator SignIn(GameModule module, Action<CloudOutcome<Option<CloudPlayer>>> report)
        {
            CloudOutcome<Option<CloudPlayer>> known = new CloudOutcome<Option<CloudPlayer>>.Failed("The installation's player's sign-in ended without an outcome.");
            yield return SignInIfKnown(module, ended => known = ended);
            bool hasNoAccount = known is CloudOutcome<Option<CloudPlayer>>.Done done && !done.Value.HasValue;
            if (!hasNoAccount)
            {
                report(known);
                yield break;
            }

            Task signIn = AuthenticationService.Instance.SignInAnonymouslyAsync();
            yield return WaitAtMost(signIn, ServiceSeconds);
            if (EndOf(signIn, "The installation's player was not signed in") is CloudOutcome.Failed notSignedIn)
            {
                report(new CloudOutcome<Option<CloudPlayer>>.Failed(notSignedIn.Reason));
            }
            else
            {
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.Some(new CloudPlayer(module, AuthenticationService.Instance.PlayerId))));
            }
        }

        /// <summary>
        /// Starts Unity's services if they have not started, then signs in the installation's player to the account whose session
        /// its profile keeps, and makes none: None when there is no session, or its account is no more. The player signed in
        /// already, with a sign-in that holds, is reported at once; one whose sign-in has lapsed, or a player of another
        /// profile, is signed out first, keeping its session. Starting the services and signing in each fail once they have
        /// taken 30 seconds.
        /// </summary>
        public static IEnumerator SignInIfKnown(GameModule module, Action<CloudOutcome<Option<CloudPlayer>>> report)
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                Task start = UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(Environment).SetProfile(InstallationProfile));
                yield return WaitAtMost(start, ServiceSeconds);
                if (EndOf(start, "Unity's services did not start") is CloudOutcome.Failed notStarted)
                {
                    report(new CloudOutcome<Option<CloudPlayer>>.Failed(notStarted.Reason));
                    yield break;
                }
            }

            IAuthenticationService authentication = AuthenticationService.Instance;
            authentication.Targeting.SetEnabled(false);
            bool inItsProfile = string.Equals(authentication.Profile, InstallationProfile, StringComparison.Ordinal);
            if (inItsProfile && authentication.IsAuthorized)
            {
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.Some(new CloudPlayer(module, authentication.PlayerId))));
                yield break;
            }

            if (authentication.IsSignedIn)
            {
                authentication.SignOut(clearCredentials: false);
            }

            if (!inItsProfile)
            {
                authentication.SwitchProfile(InstallationProfile);
            }

            if (!authentication.SessionTokenExists)
            {
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.None<CloudPlayer>()));
                yield break;
            }

            Task signIn = authentication.SignInAnonymouslyAsync(new SignInOptions { CreateAccount = false });
            yield return WaitAtMost(signIn, ServiceSeconds);
            if (FailedWith(signIn, AuthenticationErrorCodes.InvalidSessionToken))
            {
                // The session's account is no more: it was deleted, and Unity's package has forgotten the session just now.
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.None<CloudPlayer>()));
            }
            else if (EndOf(signIn, "The installation's player was not signed in again") is CloudOutcome.Failed notSignedIn)
            {
                report(new CloudOutcome<Option<CloudPlayer>>.Failed(notSignedIn.Reason));
            }
            else
            {
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.Some(new CloudPlayer(module, authentication.PlayerId))));
            }
        }

        /// <summary>
        /// Signs in the installation's player, who has no account (<see cref="SignInIfKnown"/> has said so), with their Google Play
        /// Games: to the account that is linked with it, or to a new one that is. Its session is kept like that of any other
        /// account. It fails once it has taken 30 seconds; Unity's task goes on, and a later sign-in finds what it did.
        /// </summary>
        internal static IEnumerator SignInWithPlayGames(GameModule module, PlayGamesCode code, Action<CloudOutcome<CloudPlayer>> report)
        {
            IAuthenticationService authentication = AuthenticationService.Instance;
            Task signIn = authentication.SignInWithGooglePlayGamesAsync(code.Text, new SignInOptions { CreateAccount = true });
            yield return WaitAtMost(signIn, ServiceSeconds);
            if (EndWithoutWords(signIn, "The installation's player was not signed in with Google Play Games") is CloudOutcome.Failed notSignedIn)
            {
                report(new CloudOutcome<CloudPlayer>.Failed(notSignedIn.Reason));
            }
            else
            {
                report(new CloudOutcome<CloudPlayer>.Done(new CloudPlayer(module, authentication.PlayerId)));
            }
        }

        /// <summary>
        /// Starts Unity's services if they have not started, then signs in a new anonymous player in the profile, the
        /// PlayerPrefs namespace that keeps a player's session: letters, digits, '-' and '_', at most 30. A player signed in
        /// already is signed out first, keeping its session, and the profile's saved session is forgotten, so the account is
        /// a new one.
        /// </summary>
        public static IEnumerator SignInAsNewPlayer(GameModule module, string profile, Action<CloudOutcome<CloudPlayer>> report)
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                Task start = UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName(Environment).SetProfile(profile));
                yield return new WaitUntil(() => start.IsCompleted);
                if (OutcomeOf(start, "Unity's services did not start") is CloudOutcome.Failed notStarted)
                {
                    report(new CloudOutcome<CloudPlayer>.Failed(notStarted.Reason));
                    yield break;
                }
            }

            IAuthenticationService authentication = AuthenticationService.Instance;
            authentication.Targeting.SetEnabled(false);
            if (authentication.IsSignedIn)
            {
                authentication.SignOut(clearCredentials: false);
            }

            if (!string.Equals(authentication.Profile, profile, StringComparison.Ordinal))
            {
                authentication.SwitchProfile(profile);
            }

            if (authentication.SessionTokenExists)
            {
                authentication.ClearSessionToken();
            }

            Task signIn = authentication.SignInAnonymouslyAsync();
            yield return new WaitUntil(() => signIn.IsCompleted);
            if (OutcomeOf(signIn, "The anonymous sign-in failed") is CloudOutcome.Failed notSignedIn)
            {
                report(new CloudOutcome<CloudPlayer>.Failed(notSignedIn.Reason));
            }
            else
            {
                report(new CloudOutcome<CloudPlayer>.Done(new CloudPlayer(module, authentication.PlayerId)));
            }
        }

        /// <summary>
        /// Sends a won level's record to the module's SubmitWin and reports the module's answer: accepted, with what the win
        /// earned, or refused, with the first check the record failed.
        /// </summary>
        public IEnumerator SubmitWin(ActionRecord<Exit> record, Action<CloudOutcome<WinAnswer>> report) =>
            _module.Ask(ModuleCall.SubmitWin(record), WinAnswerJson.Read, report);

        /// <summary>
        /// Asks the module's GetDaily for the lot of the server's day, which opens the player's first try at it unless it is
        /// open or counted (Q182), and reports the answer as the phone reads it.
        /// </summary>
        public IEnumerator GetDaily(Action<CloudOutcome<DailyAnswer>> report) => _module.Ask(ModuleCall.GetDaily(), DailyAnswerJson.ReadDaily, report);

        /// <summary>Asks the module's GetDaily how the server's day stands for a player whose first try has been counted, and opens none.</summary>
        public IEnumerator LookAtDaily(Action<CloudOutcome<DailyAnswer>> report) => _module.Ask(ModuleCall.LookAtDaily(), DailyAnswerJson.ReadDaily, report);

        /// <summary>Sends the record of a first try at the Daily Lot that has ended to the module's SubmitDaily, and reports its answer.</summary>
        public IEnumerator SubmitDaily(ActionRecord<Exit> record, Action<CloudOutcome<DailyRecordAnswer>> report) =>
            _module.Ask(ModuleCall.SubmitDaily(record), DailyAnswerJson.ReadRecordAnswer, report);

        /// <summary>
        /// Asks the module's GetLeague how the player stands in the league (Q184 to Q190), with the month's table when asked
        /// for, and reports the answer as the phone reads it. A player with a counted first try joins their groups with it.
        /// </summary>
        public IEnumerator GetLeague(bool withMonth, Action<CloudOutcome<LeagueAnswer>> report) =>
            _module.Ask(ModuleCall.GetLeague(withMonth), LeagueAnswerJson.ReadLeague, report);

        /// <summary>Takes the player's entries out of this week's and this month's league groups, through the module's LeaveLeague (Q190).</summary>
        public IEnumerator LeaveLeague(Action<CloudOutcome> report) => _module.Do(ModuleCall.LeaveLeague(), report);

        /// <summary>Stands this sign beside the player's name, or none, through the module's ChooseSign (Q101).</summary>
        public IEnumerator ChooseSign(Option<PlayerSign> sign, Action<CloudOutcome> report) => _module.Do(ModuleCall.ChooseSign(sign), report);

        /// <summary>Asks the module's GetProgress what is kept of the player's progress, and for their name (docs/play-games.md).</summary>
        public IEnumerator GetProgress(Action<CloudOutcome<ProgressAnswer>> report) => _module.Ask(ModuleCall.GetProgress(), ProgressAnswerJson.Read, report);

        /// <summary>Sends the phone's copy of the player's progress to the module's KeepProgress, and reports what it comes to with the one kept.</summary>
        public IEnumerator KeepProgress(ProgressCopy copy, Action<CloudOutcome<ProgressAnswer>> report) =>
            _module.Ask(ModuleCall.KeepProgress(copy), ProgressAnswerJson.Read, report);

        /// <summary>
        /// Asks the module's StartDuel for a rated duel's lot, which opens the player's try at it unless one is open (Q191),
        /// and reports the answer as the phone reads it.
        /// </summary>
        public IEnumerator StartDuel(Action<CloudOutcome<DuelStartAnswer>> report) => _module.Ask(ModuleCall.StartDuel(), DuelAnswerJson.ReadStart, report);

        /// <summary>Asks the module's CreateFriendDuel for a friend duel's lot, which opens the player's try at it unless one is open (Q196).</summary>
        public IEnumerator CreateFriendDuel(Action<CloudOutcome<DuelStartAnswer>> report) =>
            _module.Ask(ModuleCall.CreateFriendDuel(), DuelAnswerJson.ReadStart, report);

        /// <summary>Asks the module's JoinFriendDuel for the lot of the friend duel the code leads to, which opens the player's try at it.</summary>
        public IEnumerator JoinFriendDuel(FriendCode code, Action<CloudOutcome<DuelJoinAnswer>> report) =>
            _module.Ask(ModuleCall.JoinFriendDuel(code), DuelAnswerJson.ReadJoin, report);

        /// <summary>Sends the record of a duel's try that has ended to the module's SubmitDuel, and reports its answer.</summary>
        public IEnumerator SubmitDuel(ActionRecord<Exit> record, Action<CloudOutcome<DuelRecordAnswer>> report) =>
            _module.Ask(ModuleCall.SubmitDuel(record), DuelAnswerJson.ReadRecordAnswer, report);

        /// <summary>Asks the module's GetDuels for the player's rating, their open try, their waiting results and their past ones (Q194).</summary>
        public IEnumerator GetDuels(Action<CloudOutcome<DuelsAnswer>> report) => _module.Ask(ModuleCall.GetDuels(), DuelAnswerJson.ReadDuels, report);

        /// <summary>Asks the module's GetDuel for the lot and the tries of a duel of the player's that is over.</summary>
        public IEnumerator GetDuel(DuelId duel, Action<CloudOutcome<DuelReplaysAnswer>> report) =>
            _module.Ask(ModuleCall.GetDuel(duel), DuelAnswerJson.ReadReplays, report);

        /// <summary>Asks the module's BlockOpponent that the player never meets the duel's opponent again.</summary>
        public IEnumerator BlockOpponent(DuelId duel, Action<CloudOutcome<DuelBlockAnswer>> report) =>
            _module.Ask(ModuleCall.BlockOpponent(duel), DuelAnswerJson.ReadBlock, report);

        /// <summary>Says a ready-made line to the duel's opponent through the module's SayLine (Q232), and reports the one that stands.</summary>
        public IEnumerator SayLine(DuelId duel, DuelLine line, Action<CloudOutcome<DuelSayAnswer>> report) =>
            _module.Ask(ModuleCall.SayLine(duel, line), DuelAnswerJson.ReadSay, report);

        /// <summary>Asks the module's GetRatingBoard for the board's top and where the player stands (Q194).</summary>
        public IEnumerator GetRatingBoard(Action<CloudOutcome<RatingBoardAnswer>> report) =>
            _module.Ask(ModuleCall.GetRatingBoard(), RatingBoardJson.ReadBoard, report);

        /// <summary>Deletes the player's Cloud Save data, in each access class, through the module's DeleteMyData.</summary>
        public IEnumerator DeleteMyData(Action<CloudOutcome> report) => _module.Do(ModuleCall.DeleteMyData(), report);

        /// <summary>
        /// Links the account of the player, who is signed in, with their Google Play Games, and says so, or that this is linked with
        /// an account already. An account that has such a link counts as linked: it was made by a call whose answer got lost. When
        /// it fails, the account may have been deleted elsewhere, for all the phone knows: so it signs the player out, keeping the
        /// session, and the sign-in of the next call finds out.
        /// </summary>
        internal IEnumerator LinkPlayGames(PlayGamesCode code, Action<CloudOutcome<LinkAnswer>> report)
        {
            if (!IsAuthorized)
            {
                report(new CloudOutcome<LinkAnswer>.Failed("The account was not linked with Google Play Games: its player is not signed in."));
                yield break;
            }

            IAuthenticationService authentication = AuthenticationService.Instance;
            Task link = authentication.LinkWithGooglePlayGamesAsync(code.Text, new LinkOptions { ForceLink = false });
            yield return WaitAtMost(link, ServiceSeconds);
            if (FailedWith(link, AuthenticationErrorCodes.AccountAlreadyLinked))
            {
                report(new CloudOutcome<LinkAnswer>.Done(LinkAnswer.LinkedAlready));
            }
            else if (!FailedWith(link, AuthenticationErrorCodes.AccountLinkLimitExceeded)
                && EndWithoutWords(link, "The account was not linked with Google Play Games") is CloudOutcome.Failed notLinked)
            {
                authentication.SignOut(clearCredentials: false);
                report(new CloudOutcome<LinkAnswer>.Failed(notLinked.Reason));
            }
            else
            {
                report(new CloudOutcome<LinkAnswer>.Done(LinkAnswer.Linked));
            }
        }

        /// <summary>
        /// Deletes the player's account the phone's way, with DeleteAccountAsync, which also forgets its session. The account
        /// goes last, once every other piece of the player's data is gone (Q115). One that is gone already, deleted elsewhere, is
        /// done with too, and its session forgotten. It fails once it has taken 30 seconds; Unity's task goes on. Unity's package
        /// deletes whoever is signed in, so it fails too while that is not this player.
        /// </summary>
        public IEnumerator DeleteAccount(Action<CloudOutcome> report)
        {
            if (!IsAuthorized)
            {
                report(new CloudOutcome.Failed("The account was not deleted: its player is not signed in."));
                yield break;
            }

            IAuthenticationService authentication = AuthenticationService.Instance;
            Task deletion = authentication.DeleteAccountAsync();
            yield return WaitAtMost(deletion, ServiceSeconds);
            if (FailedWith(deletion, CommonErrorCodes.NotFound))
            {
                authentication.SignOut(clearCredentials: true);
                report(new CloudOutcome.Done());
            }
            else
            {
                report(EndOf(deletion, "The account was not deleted"));
            }
        }

        /// <summary>Waits until the task ends or the seconds have passed, by the real time since the game started.</summary>
        private static IEnumerator WaitAtMost(Task task, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            yield return new WaitUntil(() => task.IsCompleted || Time.realtimeSinceStartup > until);
        }

        /// <summary>The outcome of a task waited for at most a while: failed when it has not ended, otherwise as it ended.</summary>
        private static CloudOutcome EndOf(Task task, string failure) =>
            task.IsCompleted ? OutcomeOf(task, failure) : new CloudOutcome.Failed(failure + ": it took more than 30 seconds.");

        /// <summary>
        /// The same for a task that was given a code of the player's: a failure is told by the number of its error alone, as the
        /// service's own words may hold the code.
        /// </summary>
        private static CloudOutcome EndWithoutWords(Task task, string failure) => task.Exception?.InnerException is RequestFailedException refused
            ? new CloudOutcome.Failed(failure + ": error " + refused.ErrorCode.ToString(CultureInfo.InvariantCulture) + ".")
            : EndOf(task, failure);

        /// <summary>Whether the task has ended with this error of Unity's services.</summary>
        private static bool FailedWith(Task task, int errorCode) =>
            task.Exception?.InnerException is RequestFailedException failure && failure.ErrorCode == errorCode;

        /// <summary>The finished task's outcome: done, or failed with its exception's type and message, or cancelled.</summary>
        private static CloudOutcome OutcomeOf(Task finished, string failure)
        {
            if (finished.IsCanceled)
            {
                return new CloudOutcome.Failed(failure + ": the task was cancelled.");
            }

            Exception? cause = finished.Exception?.InnerException ?? finished.Exception;
            if (cause != null)
            {
                return new CloudOutcome.Failed(failure + ": " + cause.GetType().Name + ": " + cause.Message);
            }

            return new CloudOutcome.Done();
        }
    }
}
