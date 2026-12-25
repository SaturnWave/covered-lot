using System;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using CoveredLot.Core;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Json;
using PuzzleCore.Records;
using SharedClient;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.Networking;

namespace CoveredLot.Online
{
    /// <summary>
    /// The game's player on Unity Cloud (Q171): an anonymous account in the project's one environment, production (U30),
    /// signed in through Unity's Authentication package with Targeting off, so signing in sends no device attributes. The
    /// player calls the game's Cloud Code module over HTTPS with its own token, which is Cloud Code's public client API,
    /// and deletes its own data and its account as the phone will. The Daily Lot, the league and the duels sign in the
    /// installation's player (<see cref="SignIn"/>, through <see cref="InstallationPlayer"/>); the sign-in test, which runs
    /// on demand, signs in new ones. Each call is a coroutine that reports its outcome once, when it ends; the player's token is read
    /// when a request is made and is never kept or logged. Each answer's Date header, the server's clock, goes to
    /// <see cref="ServerClockRead"/>.
    /// </summary>
    public sealed class CloudPlayer
    {
        /// <summary>The project's one environment (U30).</summary>
        private const string Environment = "production";

        /// <summary>How long a call to the module may take before the request gives up.</summary>
        private const int TimeoutSeconds = 30;

        private const long HttpOk = 200;

        /// <summary>The profile the installation's player is kept in: Unity's own default, which a game that names none uses.</summary>
        private const string InstallationProfile = "default";

        /// <summary>How long Unity's own services may take, to start, to sign a player in or to delete an account, before the game stops waiting for them.</summary>
        private const float ServiceSeconds = 30f;

        /// <summary>The HTTP header that carries the server's clock, as RFC 1123 writes it.</summary>
        private const string DateHeader = "Date";

        private CloudPlayer(string id) => Id = id;

        /// <summary>The account's id, which names the player's data in every service.</summary>
        public string Id { get; }

        /// <summary>What to do with the server's clock, as each answer's Date header gives it, to the second. Nothing by default.</summary>
        public Action<UtcInstant> ServerClockRead { get; set; } = _ => { };

        /// <summary>Whether this player is the one signed in, with a sign-in that still holds.</summary>
        public bool IsAuthorized
        {
            get
            {
                IAuthenticationService authentication = AuthenticationService.Instance;
                return authentication.IsAuthorized && string.Equals(authentication.PlayerId, Id, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Signs in the installation's player, keeping its session (Q114): every sign-in signs the same account in again
        /// (<see cref="SignInIfKnown"/>), and one that finds no account, the first or the one after the account was deleted,
        /// makes the anonymous account, so that a sign-in that is done always has its player. It fails once it has taken 30
        /// seconds; Unity's task goes on, and a later sign-in finds what it did.
        /// </summary>
        public static IEnumerator SignIn(Action<CloudOutcome<Option<CloudPlayer>>> report)
        {
            CloudOutcome<Option<CloudPlayer>> known = new CloudOutcome<Option<CloudPlayer>>.Failed("The installation's player's sign-in ended without an outcome.");
            yield return SignInIfKnown(ended => known = ended);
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
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.Some(new CloudPlayer(AuthenticationService.Instance.PlayerId))));
            }
        }

        /// <summary>
        /// Starts Unity's services if they have not started, then signs in the installation's player to the account whose session
        /// its profile keeps, and makes none: None when there is no session, or its account is no more. The player signed in
        /// already, with a sign-in that holds, is reported at once; one whose sign-in has lapsed, or a player of another
        /// profile, is signed out first, keeping its session. Starting the services and signing in each fail once they have
        /// taken 30 seconds.
        /// </summary>
        public static IEnumerator SignInIfKnown(Action<CloudOutcome<Option<CloudPlayer>>> report)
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
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.Some(new CloudPlayer(authentication.PlayerId))));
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
                report(new CloudOutcome<Option<CloudPlayer>>.Done(Option.Some(new CloudPlayer(authentication.PlayerId))));
            }
        }

        /// <summary>
        /// Starts Unity's services if they have not started, then signs in a new anonymous player in the profile, the
        /// PlayerPrefs namespace that keeps a player's session: letters, digits, '-' and '_', at most 30. A player signed in
        /// already is signed out first, keeping its session, and the profile's saved session is forgotten, so the account is
        /// a new one.
        /// </summary>
        public static IEnumerator SignInAsNewPlayer(string profile, Action<CloudOutcome<CloudPlayer>> report)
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
                report(new CloudOutcome<CloudPlayer>.Done(new CloudPlayer(authentication.PlayerId)));
            }
        }

        /// <summary>
        /// Sends a won level's record to the module's SubmitWin and reports the module's answer: accepted, with what the win
        /// earned, or refused, with the first check the record failed.
        /// </summary>
        public IEnumerator SubmitWin(ActionRecord<Exit> record, Action<CloudOutcome<WinAnswer>> report)
        {
            ModuleCall call = ModuleCall.SubmitWin(record);
            CloudOutcome<string> reply = Unanswered(call);
            yield return Send(call, outcome => reply = outcome);
            report(reply switch
            {
                CloudOutcome<string>.Done done => AnswerIn(done.Value),
                CloudOutcome<string>.Failed failed => new CloudOutcome<WinAnswer>.Failed(failed.Reason),
                _ => throw new ArgumentOutOfRangeException(nameof(reply), reply, "A call reports done or failed."),
            });
        }

        /// <summary>
        /// Asks the module's GetDaily for the lot of the server's day, which opens the player's first try at it unless it is
        /// open or counted (Q182), and reports the answer as the phone reads it.
        /// </summary>
        public IEnumerator GetDaily(Action<CloudOutcome<DailyAnswer>> report) => Ask(ModuleCall.GetDaily(), DailyAnswerJson.ReadDaily, report);

        /// <summary>Sends the record of a first try at the Daily Lot that has ended to the module's SubmitDaily, and reports its answer.</summary>
        public IEnumerator SubmitDaily(ActionRecord<Exit> record, Action<CloudOutcome<DailyRecordAnswer>> report) =>
            Ask(ModuleCall.SubmitDaily(record), DailyAnswerJson.ReadRecordAnswer, report);

        /// <summary>
        /// Asks the module's GetLeague how the player stands in the league (Q184 to Q190), with the month's table when asked
        /// for, and reports the answer as the phone reads it. A player with a counted first try joins their groups with it.
        /// </summary>
        public IEnumerator GetLeague(bool withMonth, Action<CloudOutcome<LeagueAnswer>> report) =>
            Ask(ModuleCall.GetLeague(withMonth), LeagueAnswerJson.ReadLeague, report);

        /// <summary>Takes the player's entries out of this week's and this month's league groups, through the module's LeaveLeague (Q190).</summary>
        public IEnumerator LeaveLeague(Action<CloudOutcome> report) => Do(ModuleCall.LeaveLeague(), report);

        /// <summary>Stands this sign beside the player's name, or none, through the module's ChooseSign (Q101).</summary>
        public IEnumerator ChooseSign(Option<PlayerSign> sign, Action<CloudOutcome> report) => Do(ModuleCall.ChooseSign(sign), report);

        /// <summary>Asks the module's GetProgress what is kept of the player's progress, and for their name (docs/play-games.md).</summary>
        public IEnumerator GetProgress(Action<CloudOutcome<ProgressAnswer>> report) => Ask(ModuleCall.GetProgress(), ProgressAnswerJson.Read, report);

        /// <summary>Sends the phone's copy of the player's progress to the module's KeepProgress, and reports what it comes to with the one kept.</summary>
        public IEnumerator KeepProgress(ProgressCopy copy, Action<CloudOutcome<ProgressAnswer>> report) =>
            Ask(ModuleCall.KeepProgress(copy), ProgressAnswerJson.Read, report);

        /// <summary>
        /// Asks the module's StartDuel for a rated duel's lot, which opens the player's try at it unless one is open (Q191),
        /// and reports the answer as the phone reads it.
        /// </summary>
        public IEnumerator StartDuel(Action<CloudOutcome<DuelStartAnswer>> report) => Ask(ModuleCall.StartDuel(), DuelAnswerJson.ReadStart, report);

        /// <summary>Asks the module's CreateFriendDuel for a friend duel's lot, which opens the player's try at it unless one is open (Q196).</summary>
        public IEnumerator CreateFriendDuel(Action<CloudOutcome<DuelStartAnswer>> report) =>
            Ask(ModuleCall.CreateFriendDuel(), DuelAnswerJson.ReadStart, report);

        /// <summary>Asks the module's JoinFriendDuel for the lot of the friend duel the code leads to, which opens the player's try at it.</summary>
        public IEnumerator JoinFriendDuel(FriendCode code, Action<CloudOutcome<DuelJoinAnswer>> report) =>
            Ask(ModuleCall.JoinFriendDuel(code), DuelAnswerJson.ReadJoin, report);

        /// <summary>Sends the record of a duel's try that has ended to the module's SubmitDuel, and reports its answer.</summary>
        public IEnumerator SubmitDuel(ActionRecord<Exit> record, Action<CloudOutcome<DuelRecordAnswer>> report) =>
            Ask(ModuleCall.SubmitDuel(record), DuelAnswerJson.ReadRecordAnswer, report);

        /// <summary>Asks the module's GetDuels for the player's rating, their open try, their waiting results and their past ones (Q194).</summary>
        public IEnumerator GetDuels(Action<CloudOutcome<DuelsAnswer>> report) => Ask(ModuleCall.GetDuels(), DuelAnswerJson.ReadDuels, report);

        /// <summary>Asks the module's GetDuel for the lot and the tries of a duel of the player's that is over.</summary>
        public IEnumerator GetDuel(DuelId duel, Action<CloudOutcome<DuelReplaysAnswer>> report) =>
            Ask(ModuleCall.GetDuel(duel), DuelAnswerJson.ReadReplays, report);

        /// <summary>Asks the module's BlockOpponent that the player never meets the duel's opponent again.</summary>
        public IEnumerator BlockOpponent(DuelId duel, Action<CloudOutcome<DuelBlockAnswer>> report) =>
            Ask(ModuleCall.BlockOpponent(duel), DuelAnswerJson.ReadBlock, report);

        /// <summary>Says a ready-made line to the duel's opponent through the module's SayLine (Q232), and reports the one that stands.</summary>
        public IEnumerator SayLine(DuelId duel, DuelLine line, Action<CloudOutcome<DuelSayAnswer>> report) =>
            Ask(ModuleCall.SayLine(duel, line), DuelAnswerJson.ReadSay, report);

        /// <summary>Asks the module's GetRatingBoard for the board's top and where the player stands (Q194).</summary>
        public IEnumerator GetRatingBoard(Action<CloudOutcome<RatingBoardAnswer>> report) =>
            Ask(ModuleCall.GetRatingBoard(), RatingBoardJson.ReadBoard, report);

        /// <summary>Deletes the player's Cloud Save data, in each access class, through the module's DeleteMyData.</summary>
        public IEnumerator DeleteMyData(Action<CloudOutcome> report) => Do(ModuleCall.DeleteMyData(), report);

        /// <summary>Makes a call and reports its answer as this reads it.</summary>
        private IEnumerator Ask<T>(ModuleCall call, Func<string, FileLoadResult<T>> read, Action<CloudOutcome<T>> report)
            where T : class
        {
            CloudOutcome<string> reply = Unanswered(call);
            yield return Send(call, outcome => reply = outcome);
            report(Read(call, reply, read));
        }

        /// <summary>Makes a call whose answer says only that it was done.</summary>
        private IEnumerator Do(ModuleCall call, Action<CloudOutcome> report)
        {
            CloudOutcome<string> reply = Unanswered(call);
            yield return Send(call, outcome => reply = outcome);
            if (reply is CloudOutcome<string>.Failed failed)
            {
                report(new CloudOutcome.Failed(failed.Reason));
            }
            else
            {
                report(new CloudOutcome.Done());
            }
        }

        /// <summary>
        /// Deletes the player's account the phone's way, with DeleteAccountAsync, which also forgets its session. The account
        /// goes last, once every other piece of the player's data is gone (Q115). One that is gone already, deleted elsewhere, is
        /// done with too, and its session forgotten. It fails once it has taken 30 seconds; Unity's task goes on.
        /// </summary>
        public IEnumerator DeleteAccount(Action<CloudOutcome> report)
        {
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

        /// <summary>
        /// Posts the call to the module with the signed-in player's token and reports the body of a 200 answer. Any other
        /// answer fails with its status and Cloud Code's error text, and no answer with the request's error. The clock of
        /// any answer with a Date header that reads goes to <see cref="ServerClockRead"/> first.
        /// </summary>
        private IEnumerator Send(ModuleCall call, Action<CloudOutcome<string>> report)
        {
            string projectId = Application.cloudProjectId;
            if (string.IsNullOrEmpty(projectId))
            {
                report(new CloudOutcome<string>.Failed(call.Function + " was not sent: the game is linked to no Unity Cloud project."));
                yield break;
            }

            IAuthenticationService authentication = AuthenticationService.Instance;
            if (!authentication.IsAuthorized)
            {
                report(new CloudOutcome<string>.Failed(call.Function + " was not sent: no player is signed in."));
                yield break;
            }

            using var request = new UnityWebRequest(call.AddressIn(projectId), UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(call.Body)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds,
            };
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + authentication.AccessToken);
            yield return request.SendWebRequest();
            if (ServerClockOf(request).TryGet(out UtcInstant serverNow))
            {
                ServerClockRead(serverNow);
            }

            if (request.result == UnityWebRequest.Result.Success && request.responseCode == HttpOk)
            {
                report(new CloudOutcome<string>.Done(request.downloadHandler.text));
            }
            else if (request.result == UnityWebRequest.Result.ProtocolError || request.result == UnityWebRequest.Result.Success)
            {
                report(new CloudOutcome<string>.Failed(
                    call.Function + " answered " + request.responseCode.ToString(CultureInfo.InvariantCulture) + ": " + request.downloadHandler.text));
            }
            else
            {
                report(new CloudOutcome<string>.Failed(call.Function + " got no answer: " + request.error));
            }
        }

        /// <summary>The server's clock as the answer's Date header gives it (RFC 1123, in UTC), to the second; None without a header that reads.</summary>
        private static Option<UtcInstant> ServerClockOf(UnityWebRequest request)
        {
            string? date = request.GetResponseHeader(DateHeader);
            return date is not null
                && DateTimeOffset.TryParseExact(date, "r", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset at)
                ? Option.Some(new UtcInstant(at.ToUnixTimeSeconds()))
                : Option.None<UtcInstant>();
        }

        /// <summary>
        /// The answer in a call's reply, as the reader reads it; a reply that does not read fails with the paths of the
        /// problems found, but not their wording, which may quote what the answer holds, such as a lot's text.
        /// </summary>
        private static CloudOutcome<T> Read<T>(ModuleCall call, CloudOutcome<string> reply, Func<string, FileLoadResult<T>> read)
            where T : class
        {
            switch (reply)
            {
                case CloudOutcome<string>.Failed failed:
                    return new CloudOutcome<T>.Failed(failed.Reason);
                case CloudOutcome<string>.Done done:
                    switch (read(done.Value))
                    {
                        case FileLoadResult<T>.Loaded loaded:
                            return new CloudOutcome<T>.Done(loaded.Value);
                        case FileLoadResult<T>.Invalid invalid:
                            var paths = new StringBuilder(call.Function + "'s answer does not read at:");
                            foreach (FileProblem problem in invalid.Problems)
                            {
                                paths.Append(' ').Append(problem.Path).Append(';');
                            }

                            return new CloudOutcome<T>.Failed(paths.ToString());
                        case var other:
                            throw new UnknownEngineCaseException(other);
                    }

                default:
                    throw new ArgumentOutOfRangeException(nameof(reply), reply, "A call reports done or failed.");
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

        /// <summary>Whether the task has ended with this error of Unity's services.</summary>
        private static bool FailedWith(Task task, int errorCode) =>
            task.Exception?.InnerException is RequestFailedException failure && failure.ErrorCode == errorCode;

        /// <summary>What a call reports until its request ends: it has had no answer.</summary>
        private static CloudOutcome<string> Unanswered(ModuleCall call) =>
            new CloudOutcome<string>.Failed(call.Function + " ended without an outcome.");

        /// <summary>SubmitWin's answer in Cloud Code's reply; a reply that does not read fails with each problem found.</summary>
        private static CloudOutcome<WinAnswer> AnswerIn(string reply)
        {
            switch (WinAnswerJson.Read(reply))
            {
                case FileLoadResult<WinAnswer>.Loaded loaded:
                    return new CloudOutcome<WinAnswer>.Done(loaded.Value);
                case FileLoadResult<WinAnswer>.Invalid invalid:
                    var problems = new StringBuilder("SubmitWin's answer does not read:");
                    foreach (FileProblem problem in invalid.Problems)
                    {
                        problems.Append(' ').Append(problem.Path).Append(' ').Append(problem.Message).Append(';');
                    }

                    return new CloudOutcome<WinAnswer>.Failed(problems.ToString());
                case var other:
                    throw new UnknownEngineCaseException(other);
            }
        }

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
