using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine.Networking;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Unity on one phone, as the game's Online part finds it: the sign-in package, which keeps the session of the player it
    /// signed in last over a stop of the game, the web requests and the coroutines. Every call to the servers goes out over the
    /// phone's line, on which the test loses it, or its answer, or holds the answer back.
    /// </summary>
    internal sealed class PhoneService : IAuthenticationService
    {
        [ThreadStatic]
        private static PhoneService? _current;

        private readonly UnityServers _servers;
        private readonly PhoneLine _line;
        private Coroutines _routines = new();

        /// <summary>The account that is signed in, until the game is stopped.</summary>
        private Option<string> _signedIn = Option.None<string>();

        public PhoneService(UnityServers servers, PhoneLine line)
        {
            _servers = servers;
            _line = line;
        }

        /// <summary>The phone whose game runs now.</summary>
        public static PhoneService Current => _current ?? throw new XunitException("Unity is called outside a phone's game.");

        /// <summary>The warnings the game has logged.</summary>
        public List<string> Log { get; } = new();

        /// <summary>The account that the kept session leads to. It may have been deleted elsewhere.</summary>
        public Option<string> Session { get; private set; } = Option.None<string>();

        public ServicesInitializationState State { get; private set; }

        public bool IsSignedIn => _signedIn.HasValue;

        public bool IsAuthorized => _signedIn.HasValue;

        public bool SessionTokenExists => Session.HasValue;

        public string PlayerId => _signedIn.Or(string.Empty);

        public string AccessToken => UnityServers.KeyOf(PlayerId);

        public string Profile => "default";

        public TargetingSettings Targeting { get; } = new();

        /// <summary>The game starts, for the first time or once it was stopped: of what ran before nothing is left but the session.</summary>
        public void GameStarts()
        {
            _routines = new Coroutines();
            _signedIn = Option.None<string>();
            State = ServicesInitializationState.Uninitialized;
        }

        /// <summary>The game starts a coroutine.</summary>
        public void Run(IEnumerator routine) => InTheGame(() => _routines.Run(routine));

        /// <summary>The phone is signed in to the account.</summary>
        public void SignedInTo(string account)
        {
            Session = Option.Some(account);
            _signedIn = Session;
        }

        public Task StartAsync()
        {
            State = ServicesInitializationState.Initialized;
            return Task.CompletedTask;
        }

        public Task SignInAnonymouslyAsync(SignInOptions? options = null)
        {
            bool makesOne = options?.CreateAccount ?? true;
            if (_signedIn.HasValue || makesOne == Session.TryGet(out string? session))
            {
                throw new XunitException("The game signs in to the account whose session the phone keeps, and makes one only without any.");
            }

            return makesOne
                ? Ask(PhoneAccounts.MakeCall, _servers.Make, SignedInTo)
                : Ask(PhoneAccounts.SignInAgainCall, () => _servers.SignIn(session!), SignedInTo, refused: () => Session = Option.None<string>());
        }

        public Task SignInWithGooglePlayGamesAsync(string authCode, SignInOptions options) => !_signedIn.HasValue && options.CreateAccount
            ? Ask(PhoneAccounts.LinkCall, () => _servers.SignInOrMake(authCode), SignedInTo)
            : throw new XunitException("The package signs nobody in over somebody else, and here one is wanted in any case.");

        public Task LinkWithGooglePlayGamesAsync(string authCode, LinkOptions options)
        {
            string account = _signedIn.TryGet(out string? here) && !options.ForceLink
                ? here
                : throw new XunitException("A link is for the account that is signed in, and takes no other's away.");
            return Ask(PhoneAccounts.LinkCall, () => Done(() => _servers.Link(account, authCode), account), _ => { });
        }

        public Task DeleteAccountAsync()
        {
            string account = _signedIn.TryGet(out string? here) ? here : throw new XunitException("There is nobody signed in to delete.");
            return Ask(PhoneAccounts.DeleteAccountCall, () => Done(() => _servers.Delete(account), account), _ => SignOut(clearCredentials: true));
        }

        public void SignOut(bool clearCredentials)
        {
            _signedIn = Option.None<string>();
            Session = clearCredentials ? Option.None<string>() : Session;
        }

        public void SwitchProfile(string profile) => throw new XunitException("The phone's one account lies in the package's own profile.");

        public void ClearSessionToken() => throw new XunitException("The game forgets the way to the phone's account.");

        /// <summary>A web request of the game's goes out, and its answer comes back to it.</summary>
        public UnityWebRequestAsyncOperation Send(UnityWebRequest request)
        {
            if (request.timeout <= 0)
            {
                throw new XunitException("A request would wait for ever.");
            }

            var operation = new UnityWebRequestAsyncOperation();
            _line.Ask(NameOf(request), () => _servers.AnswerTo(request), answer =>
            {
                if (answer.TryGet(out (long Status, string Body) came))
                {
                    request.responseCode = came.Status;
                    request.downloadHandler.text = came.Body;
                    request.result = came.Status < 400 ? UnityWebRequest.Result.Success : UnityWebRequest.Result.ProtocolError;
                }
                else
                {
                    request.error = "Cannot resolve destination host";
                    request.result = UnityWebRequest.Result.ConnectionError;
                }

                operation.isDone = true;
                InTheGame(_routines.GoOn);
            });
            return operation;
        }

        /// <summary>What the tests call the request by, as they call the link's step it is of.</summary>
        private string NameOf(UnityWebRequest request)
        {
            bool isOwn = UnityServers.AccountIn(request) == Session;
            return UnityServers.FunctionIn(request).Or(request.method) switch
            {
                ModuleCall.GetProgressFunction => isOwn ? PhoneAccounts.LookHereCall : PhoneAccounts.LookThereCall,
                ModuleCall.KeepProgressFunction when isOwn => PhoneAccounts.BringHereCall,
                ModuleCall.DeleteMyDataFunction => isOwn ? PhoneAccounts.DeleteDataCall : PhoneAccounts.DeleteThereCall,
                UnityWebRequest.kHttpVerbPOST => PhoneAccounts.LookThereCall,
                UnityWebRequest.kHttpVerbDELETE when !isOwn => PhoneAccounts.DeleteThereCall,
                string other when _servers.ModuleRefusal.HasValue => other,
                string other => throw new XunitException("The link has no call for " + other + (isOwn ? " here." : " there.")),
            };
        }

        private static T Done<T>(Action call, T value)
        {
            call();
            return value;
        }

        /// <summary>The package asks the sign-in service, and changes what it keeps once the answer is there.</summary>
        private Task Ask(string name, Func<string> atTheService, Action<string> done, Action? refused = null)
        {
            var end = new TaskCompletionSource();
            _line.Ask(name, () => Answered(atTheService), answer =>
            {
                if (!answer.TryGet(out (string Account, Option<RequestFailedException> Refusal) came))
                {
                    end.SetException(new RequestFailedException(CommonErrorCodes.TransportError, "Network Error"));
                }
                else if (came.Refusal.TryGet(out RequestFailedException? refusal))
                {
                    refused?.Invoke();
                    end.SetException(refusal);
                }
                else
                {
                    done(came.Account);
                    end.SetResult();
                }

                InTheGame(_routines.GoOn);
            });
            return end.Task;
        }

        private static (string Account, Option<RequestFailedException> Refusal) Answered(Func<string> atTheService)
        {
            try
            {
                return (atTheService(), Option.None<RequestFailedException>());
            }
            catch (RequestFailedException refusal)
            {
                return (string.Empty, Option.Some(refusal));
            }
        }

        /// <summary>Unity's calls made meanwhile are this phone's.</summary>
        private void InTheGame(Action goesOn)
        {
            PhoneService? before = _current;
            _current = this;
            try
            {
                goesOn();
            }
            finally
            {
                _current = before;
            }
        }
    }
}
