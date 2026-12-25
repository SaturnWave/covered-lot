using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// How the phone reaches an account of the player's beside its own (docs/play-games.md): the calls it makes to Unity's sign-in
    /// service itself, over that service's published web interface (the Player Authentication Client API). Unity's package is not
    /// asked. It knows one player at a time, and keeps the key of whoever it signed in last where the phone's own account has its:
    /// an answer that came late would leave the phone in the wrong one.
    /// </summary>
    public static class OtherAccountCall
    {
        /// <summary>The header that names the game's project.</summary>
        public const string ProjectHeader = "ProjectId";

        /// <summary>The header that names the project's environment.</summary>
        public const string EnvironmentHeader = "UnityEnvironment";

        /// <summary>The project's one environment (U30).</summary>
        public const string Environment = "production";

        /// <summary>Where the sign-in goes that leads to the account linked with the Google Play Games of a code's player.</summary>
        public const string SignInAddress = Service + "authentication/external-token/google-play-games";

        private const string Service = "https://player-auth.services.api.unity.com/v1/";

        /// <summary>The most characters taken for an id and for a key, several times as many as Unity's have.</summary>
        private const int MostOfAnId = 128;
        private const int MostOfAKey = 8192;

        /// <summary>What the sign-in sends: the code, and that no account is to be made when none is linked.</summary>
        public static string SignInBody(PlayGamesCode code) => JsonWriter.Canonical(new JsonObject(new[]
        {
            new JsonMember("signInOnly", JsonBoolean.True),
            new JsonMember("token", new JsonString(code.Text)),
        }));

        /// <summary>Where the account itself is deleted, by its own key.</summary>
        public static string AddressOf(OtherAccount account) => Service + "users/" + account.Id;

        /// <summary>
        /// The account in the sign-in's answer; None when there is none in it that can be used: its id has to be letters, digits,
        /// '-' and '_' alone, since it goes into an address, and its key printed characters alone, since it goes into a header.
        /// The answer's other members are Unity's and are left alone.
        /// </summary>
        public static Option<OtherAccount> Read(string answer)
        {
            var problems = new List<FileProblem>();
            JsonFields? fields = JsonReader.Parse(answer) is JsonParseResult.Parsed parsed ? JsonFields.Of(parsed.Value, "$", problems) : null;
            string? id = fields?.RequiredString("userId");
            string? key = fields?.RequiredString("idToken");
            return id is not null && IsAnId(id) && key is not null && IsAKey(key)
                ? Option.Some(new OtherAccount(id, key))
                : Option.None<OtherAccount>();
        }

        private static bool IsAnId(string text) =>
            text.Length > 0 && text.Length <= MostOfAnId
            && text.All(character => (character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z')
                || (character >= '0' && character <= '9') || character == '-' || character == '_');

        private static bool IsAKey(string text) => text.Length > 0 && text.Length <= MostOfAKey && text.All(character => character > ' ' && character <= '~');
    }
}
