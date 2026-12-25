using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Online;
using CoveredLotCloud;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine.Networking;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Unity's servers as one phone reaches them: the sign-in service, by the package's calls and by its published web interface,
    /// and the game's module, which runs in memory over its own code. The accounts and the Cloud Save are those of the test, which
    /// its phones share. A key opens an account's data also once the account is deleted, as a token does for up to an hour. A
    /// request out of form fails the test.
    /// </summary>
    internal sealed class UnityServers
    {
        public const string ProjectId = "project-1";
        public const string Environment = "production";

        private const string KeyStart = "key-of-";
        private const string SessionStart = "session-of-";
        private const string CodeStart = "code-of-";
        private const string AccountsAddress = "https://player-auth.services.api.unity.com/v1/users/";
        private const string ModulesAddress = "https://cloud-code.services.api.unity.com/v1/projects/" + ProjectId + "/modules/";

        [ThreadStatic]
        private static LinkedAgain _saysOfALinkThatIsThere;

        private readonly MemoryPlayers _players;
        private readonly MemoryProgressCloud _cloud;
        private readonly string _moduleAddress;

        /// <summary>Google's codes that a call of this phone's has brought. Each is good for one.</summary>
        private readonly HashSet<string> _usedCodes = new(StringComparer.Ordinal);

        private int _codesGiven;

        /// <param name="players">The accounts there are.</param>
        /// <param name="cloud">What the module keeps of each.</param>
        /// <param name="module">The one of the game's modules that is there.</param>
        public UnityServers(MemoryPlayers players, MemoryProgressCloud cloud, GameModule module)
        {
            _players = players;
            _cloud = cloud;
            _moduleAddress = ModulesAddress + (module == GameModule.Players ? "CoveredLotLive/" : "CoveredLotCloud/");
        }

        /// <summary>What the sign-in service answers to every phone of the running test when an account is linked anew with the same player.</summary>
        public static LinkedAgain SaysOfALinkThatIsThere
        {
            get => _saysOfALinkThatIsThere;
            set => _saysOfALinkThatIsThere = value;
        }

        /// <summary>What the module's address answers to every call; None while the module takes them.</summary>
        public Option<(long Status, string Body)> ModuleRefusal { get; set; } = Option.None<(long Status, string Body)>();

        /// <summary>Whether the text holds a key, a session or a code.</summary>
        public static bool HoldsASecret(string text) =>
            new[] { KeyStart, SessionStart, CodeStart }.Any(start => text.Contains(start, StringComparison.Ordinal));

        /// <summary>The key to an account, as its phone has it once signed in.</summary>
        public static string KeyOf(string account) => KeyStart + account;

        /// <summary>A new code of Google's for its player.</summary>
        public string NewCodeOf(string google) => CodeStart + google + "." + SampleCopies.Number(++_codesGiven);

        /// <summary>A new account, of nobody yet.</summary>
        public string Make() => _players.Make();

        /// <summary>The account of the session, which is no more when it has been deleted.</summary>
        public string SignIn(string session) => _players.Has(session)
            ? session
            : throw new RequestFailedException(AuthenticationErrorCodes.InvalidSessionToken, "INVALID_SESSION_TOKEN");

        /// <summary>The account that the code's player is linked with, or a new one that is.</summary>
        public string SignInOrMake(string code)
        {
            string google = PlayerOf(code);
            if (!_players.OfGoogles(google).TryGet(out string? account))
            {
                account = _players.Make();
                _players.Link(google, account);
            }

            return account;
        }

        /// <summary>Links the account with the code's player.</summary>
        public void Link(string account, string code)
        {
            string google = PlayerOf(code);
            if (!_players.Has(account))
            {
                throw new RequestFailedException(CommonErrorCodes.NotFound, "RESOURCE_NOT_FOUND");
            }

            if (!_players.OfGoogles(google).TryGet(out string? linked))
            {
                _players.Link(google, account);
            }
            else if (linked != account || SaysOfALinkThatIsThere == LinkedAgain.AlreadyLinked)
            {
                throw new RequestFailedException(AuthenticationErrorCodes.AccountAlreadyLinked, "ENTITY_EXISTS: " + code);
            }
            else if (SaysOfALinkThatIsThere == LinkedAgain.LimitExceeded)
            {
                throw new RequestFailedException(AuthenticationErrorCodes.AccountLinkLimitExceeded, "LINKED_ACCOUNT_LIMIT_EXCEEDED: " + code);
            }
        }

        public void Delete(string account)
        {
            if (!_players.Has(account))
            {
                throw new RequestFailedException(CommonErrorCodes.NotFound, "RESOURCE_NOT_FOUND");
            }

            _players.Delete(account);
        }

        /// <summary>The account whose key the request carries; None for the sign-in, which carries none.</summary>
        public static Option<string> AccountIn(UnityWebRequest request)
        {
            const string Start = "Bearer " + KeyStart;
            return request.Headers.TryGetValue("Authorization", out string? key) && key.StartsWith(Start, StringComparison.Ordinal)
                ? Option.Some(key[Start.Length..])
                : Option.None<string>();
        }

        /// <summary>The module's function the request calls; None when it goes to the sign-in service.</summary>
        public Option<string> FunctionIn(UnityWebRequest request) =>
            request.url.StartsWith(_moduleAddress, StringComparison.Ordinal) ? Option.Some(request.url[_moduleAddress.Length..]) : Option.None<string>();

        /// <summary>What the servers answer to a request.</summary>
        public (long Status, string Body) AnswerTo(UnityWebRequest request)
        {
            if (FunctionIn(request).TryGet(out string? function))
            {
                return AnswerOfTheModule(function, AccountIn(request).Or(string.Empty), request.Body);
            }

            if (request.url.StartsWith(ModulesAddress, StringComparison.Ordinal))
            {
                throw new XunitException("A call goes to a module that is not this phone's: " + request.url + ".");
            }

            if (request.Headers[OtherAccountCall.ProjectHeader] != ProjectId || request.Headers[OtherAccountCall.EnvironmentHeader] != Environment)
            {
                throw new XunitException("A request names another project or environment.");
            }

            return request.method == UnityWebRequest.kHttpVerbDELETE ? AnswerToADeletion(request) : AnswerToASignIn(request);
        }

        private (long Status, string Body) AnswerOfTheModule(string function, string account, string body)
        {
            if (ModuleRefusal.TryGet(out (long Status, string Body) refusal))
            {
                return refusal;
            }

            var copies = new ProgressCopies(_cloud, account);
            switch (function)
            {
                case ModuleCall.GetProgressFunction:
                    return (200, PhoneLine.Reply(copies.GetAsync().GetAwaiter().GetResult()));
                case ModuleCall.KeepProgressFunction:
                    string copy = (string?)JObject.Parse(body)["params"]?["copy"] ?? throw new XunitException("KeepProgress is called without a copy.");
                    return (200, PhoneLine.Reply(copies.KeepAsync(copy).GetAwaiter().GetResult()));
                case ModuleCall.DeleteMyDataFunction:
                    _cloud.Delete(account);
                    return (200, "{\"output\":null}");
                default:
                    throw new XunitException("The link calls the module's " + function + ".");
            }
        }

        private (long Status, string Body) AnswerToASignIn(UnityWebRequest request)
        {
            JObject body = JObject.Parse(request.Body);
            if (request.url != OtherAccountCall.SignInAddress || (bool?)body["signInOnly"] != true)
            {
                throw new XunitException("The sign-in to the other account goes elsewhere, or would make one.");
            }

            string code = (string?)body["token"] ?? string.Empty;
            return _players.OfGoogles(PlayerOf(code)).TryGet(out string? account)
                ? (200, new JObject
                {
                    ["userId"] = account,
                    ["idToken"] = KeyOf(account),
                    ["sessionToken"] = SessionStart + account,
                    ["expiresIn"] = 3600,
                    ["lastNotificationDate"] = null,
                }.ToString())
                : (404, "{\"title\":\"ENTITY_NOT_FOUND\",\"detail\":\"" + code + "\"}");
        }

        private (long Status, string Body) AnswerToADeletion(UnityWebRequest request)
        {
            string account = AccountIn(request).Or(string.Empty);
            if (request.url != AccountsAddress + account)
            {
                throw new XunitException("An account is deleted with another's key.");
            }

            bool isThere = _players.Has(account);
            _players.Delete(account);
            return isThere ? (204, string.Empty) : (404, "{\"title\":\"RESOURCE_NOT_FOUND\"}");
        }

        /// <summary>Google's player, whose code it is.</summary>
        private string PlayerOf(string code) => code.StartsWith(CodeStart, StringComparison.Ordinal) && _usedCodes.Add(code)
            ? code[CodeStart.Length..code.LastIndexOf('.')]
            : throw new XunitException("A code of Google's is brought twice, or is none.");
    }
}
