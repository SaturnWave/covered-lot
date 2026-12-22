using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Unity's services as the check program's runs reach them, offline: each anonymous sign-up gives a new player, the test's
    /// own module answers the module's functions, and no player ever holds a Cloud Save item of their own. A test can change
    /// what a function's call of a number answers, have it fail before it reaches the module, or do something right before it.
    /// Any other address fails the test.
    /// </summary>
    internal sealed class UnityStandIn : HttpMessageHandler
    {
        private const string Modules = "/modules/" + ModuleCall.ModuleName + "/";

        /// <summary>Has a time in an answer stay the text the module wrote.</summary>
        private static readonly JsonSerializerSettings Texts = new() { DateParseHandling = DateParseHandling.None };

        private readonly Func<string, string, JObject, Task<object?>> _module;
        private readonly Dictionary<string, List<JToken>> _answers = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _calls = new(StringComparer.Ordinal);
        private readonly Dictionary<(string Function, int Call), Func<JToken, JToken>> _changes = new();
        private readonly Dictionary<(string Function, int Call), Action> _before = new();
        private readonly HashSet<(string Function, int Call)> _failing = new();
        private int _players;

        /// <summary>The module, given a player's id, a function's name and the call's parameters, gives the function's answer.</summary>
        public UnityStandIn(Func<string, string, JObject, Task<object?>> module) => _module = module;

        /// <summary>The id of the player of the number, from 1, in the order of the sign-ups.</summary>
        public static string PlayerOf(int number) => number.ToString("0000", CultureInfo.InvariantCulture) + "-player-of-the-test";

        /// <summary>How often the function was called.</summary>
        public int CallsOf(string function) => _calls.TryGetValue(function, out int calls) ? calls : 0;

        /// <summary>What the function answered so far, as the module gave it, in the order the answers came.</summary>
        public IReadOnlyList<JToken> AnswersOf(string function) => _answers.TryGetValue(function, out List<JToken>? answers) ? answers : Array.Empty<JToken>();

        /// <summary>Changes the answer to the function's call of the number, from 1, before it is sent.</summary>
        public void Change(string function, int call, Func<JToken, JToken> change) => _changes.Add((function, call), change);

        /// <summary>Does this right before the function's call of the number reaches the module.</summary>
        public void Before(string function, int call, Action act) => _before.Add((function, call), act);

        /// <summary>Has the function's call of the number answer with an error, as a call the gateway drops: the module never sees it.</summary>
        public void Fail(string function, int call) => _failing.Add((function, call));

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri?.AbsolutePath ?? "";
            if (path.EndsWith("/authentication/anonymous", StringComparison.Ordinal))
            {
                string player = PlayerOf(++_players);
                return Json(HttpStatusCode.OK, new JObject { ["userId"] = player, ["idToken"] = player, ["sessionToken"] = "session of " + player });
            }

            string caller = request.Headers.Authorization?.Parameter ?? throw new XunitException(path + " is called by no player.");
            if (path.EndsWith("/items", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.OK, new JObject { ["results"] = new JArray() });
            }

            int function = path.IndexOf(Modules, StringComparison.Ordinal);
            if (function < 0 || request.Content is null)
            {
                throw new XunitException("The stand-in knows no " + request.Method + " " + path + ".");
            }

            JObject body = JObject.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
            return await CallAsync(caller, path[(function + Modules.Length)..], body.Value<JObject>("params") ?? new JObject());
        }

        private async Task<HttpResponseMessage> CallAsync(string player, string function, JObject parameters)
        {
            int call = CallsOf(function) + 1;
            _calls[function] = call;
            if (_failing.Contains((function, call)))
            {
                return Json(HttpStatusCode.GatewayTimeout, new JObject { ["title"] = "Gateway Timeout" });
            }

            if (_before.TryGetValue((function, call), out Action? act))
            {
                act();
            }

            object? answer = await _module(player, function, parameters);
            JToken given = JsonConvert.DeserializeObject<JToken>(JsonConvert.SerializeObject(answer), Texts) ?? JValue.CreateNull();
            JToken sent = _changes.TryGetValue((function, call), out Func<JToken, JToken>? change) ? change(given.DeepClone()) : given;
            if (!_answers.TryGetValue(function, out List<JToken>? answers))
            {
                _answers[function] = answers = new List<JToken>();
            }

            answers.Add(given);
            return Json(HttpStatusCode.OK, new JObject { ["output"] = sent });
        }

        private static HttpResponseMessage Json(HttpStatusCode status, JObject body) =>
            new(status) { Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json") };
    }
}
