using System;
using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Progress
{
    /// <summary>
    /// What the phone keeps of its link with the copy of the player's progress (<see cref="LinkBook"/>), in canonical JSON:
    /// <code>
    /// { "format": "covered-lot-link", "formatVersion": 1, "phone": "0123456789abcdef0123456789abcdef", "link": "met" }
    /// </code>
    /// "phone" is there from the first link on. "link" is there while the phone is linked: "not-met" until it has taken in what is
    /// kept of the player, and then "met". Reading is strict: a text that holds anything else is no book.
    /// </summary>
    public static class LinkBookJson
    {
        public const string Format = "covered-lot-link";
        public const int FormatVersion = 1;

        private const string PhoneMember = "phone";
        private const string LinkMember = "link";
        private const string NotMet = "not-met";
        private const string Met = "met";

        public static string Write(LinkBook book)
        {
            List<JsonMember> members = BookJson.Begin(Format, FormatVersion);
            if (book.Phone.TryGet(out PhoneId? phone))
            {
                members.Add(new JsonMember(PhoneMember, new JsonString(phone.Text)));
            }

            if (book.State != LinkState.NotLinked)
            {
                members.Add(new JsonMember(LinkMember, new JsonString(NameOf(book.State))));
            }

            return JsonWriter.Canonical(new JsonObject(members));
        }

        /// <summary>The book the text holds, or every problem found, each with its path.</summary>
        public static FileLoadResult<LinkBook> Read(string text) => BookJson.Read<LinkBook>(text, Format, FormatVersion, (root, _) => BookOf(root));

        private static LinkBook? BookOf(JsonFields root)
        {
            bool phoneReads = AnswerFields.OptionalNamedIn(root, PhoneMember, PhoneId.Parse, "is no phone's name", out Option<PhoneId> phone);
            bool linkReads = AnswerFields.OptionalNamedIn(root, LinkMember, StateNamed, "is neither not-met nor met", out Option<LinkState> link);
            if (!phoneReads || !linkReads)
            {
                return null;
            }

            if (link.HasValue && !phone.HasValue)
            {
                root.Report(LinkMember, "is there without the phone's name");
                return null;
            }

            return new LinkBook(phone, link.Or(LinkState.NotLinked));
        }

        private static string NameOf(LinkState state) => state switch
        {
            LinkState.NotMet => NotMet,
            LinkState.Met => Met,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "The book names only the states of a phone that is linked."),
        };

        private static Option<LinkState> StateNamed(string name) => name switch
        {
            NotMet => Option.Some(LinkState.NotMet),
            Met => Option.Some(LinkState.Met),
            _ => Option.None<LinkState>(),
        };
    }
}
