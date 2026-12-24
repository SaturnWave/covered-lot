using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Accounts
{
    /// <summary>
    /// What the phone keeps of the player's account online (<see cref="AccountBook"/>), in canonical JSON:
    /// <code>
    /// { "format": "covered-lot-account", "formatVersion": 1, "code": "7KQ4M2XH9T" }
    /// </code>
    /// A phone with no account has no "code". Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class AccountBookJson
    {
        public const string Format = "covered-lot-account";
        public const int FormatVersion = 1;

        private const string CodeMember = "code";

        public static string Write(AccountBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            if (book.Code.TryGet(out PlayerCode? code))
            {
                members.Add(new JsonMember(CodeMember, new JsonString(code.Text)));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<AccountBook> Read(string text) => BookJson.Read<AccountBook>(text, Format, FormatVersion, (root, _) => BookOf(root));

        private static AccountBook? BookOf(JsonFields root)
        {
            if (root.Optional(CodeMember) == null)
            {
                return AccountBook.Empty;
            }

            if (!(root.RequiredString(CodeMember) is string text))
            {
                return null;
            }

            if (PlayerCode.Parse(text).TryGet(out PlayerCode? code))
            {
                return new AccountBook(Option.Some(code));
            }

            root.Report(CodeMember, "is no player's code");
            return null;
        }
    }
}
