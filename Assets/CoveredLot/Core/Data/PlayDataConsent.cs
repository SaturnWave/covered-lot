using System;
using PuzzleCore;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// The player's answer on the consent screen (P12 item 8; design decision 5, Q92; texts/consent.md, P12-2): nothing is
    /// logged, kept or sent until it is <see cref="Sending"/>, a tester's, or <see cref="Sharing"/>, a player's (Q112). An
    /// answer keeps the moment, by the phone's clock, and a choice keeps the notice's version it was made under. A phone that
    /// keeps no answer has not been asked. Closed set.
    /// </summary>
    public abstract class PlayDataConsent
    {
        private PlayDataConsent(UtcInstant at) => At = at;

        /// <summary>When the player answered, by the phone's clock.</summary>
        public UtcInstant At { get; }

        /// <summary>
        /// The notice this build's consent screen shows, under which every answer is given: the version
        /// <see cref="Copy.NoticeVersionName"/> names. Asking again once the notice changes (consent.md's P12-7) comes with
        /// the first new notice.
        /// </summary>
        public static NoticeVersion CurrentNotice =>
            NoticeVersion.Parse(Copy.NoticeVersionName).TryGet(out NoticeVersion notice)
                ? notice
                : throw new InvalidOperationException("The notice's version, " + Copy.NoticeVersionName + ", is no notice version.");

        /// <summary>What a player is told before they choose whether to share how they play.</summary>
        public static NoticeVersion SharingNotice =>
            NoticeVersion.Parse("share-1").TryGet(out NoticeVersion notice) ? notice : throw new InvalidOperationException("share-1 is no notice version.");

        /// <summary>"Send my play data", under the notice of this version.</summary>
        public sealed class Sending : PlayDataConsent
        {
            public Sending(NoticeVersion notice, UtcInstant at)
                : base(at)
            {
                Notice = notice.IsDefault ? throw new ArgumentException("A choice names its notice.", nameof(notice)) : notice;
            }

            public NoticeVersion Notice { get; }
        }

        /// <summary>
        /// A player lets the game share how they play (Q112), under the notice of this version. The id is made for this
        /// choice alone, at random: it says nothing of the player's account or phone, and one who stops and shares again
        /// gets another.
        /// </summary>
        public sealed class Sharing : PlayDataConsent
        {
            public Sharing(TesterId player, NoticeVersion notice, UtcInstant at)
                : base(at)
            {
                Player = player.IsDefault ? throw new ArgumentException("Whoever shares has an id for it.", nameof(player)) : player;
                Notice = notice.IsDefault ? throw new ArgumentException("A choice names its notice.", nameof(notice)) : notice;
            }

            /// <summary>Whose play data it is, wherever it goes.</summary>
            public TesterId Player { get; }

            public NoticeVersion Notice { get; }
        }

        /// <summary>
        /// "Play without sending", under the notice of this version: nothing starts (P12-3). A player who shared until now
        /// stops with it, and what was sent is deleted.
        /// </summary>
        public sealed class NotSending : PlayDataConsent
        {
            public NotSending(NoticeVersion notice, UtcInstant at)
                : base(at)
            {
                Notice = notice.IsDefault ? throw new ArgumentException("A choice names its notice.", nameof(notice)) : notice;
            }

            public NoticeVersion Notice { get; }
        }

        /// <summary>
        /// "Stop sending and delete my test data": the data waiting on the phone is deleted, the destination is asked to
        /// delete everything it was sent, and nothing is sent again from this install.
        /// </summary>
        public sealed class Withdrawn : PlayDataConsent
        {
            public Withdrawn(UtcInstant at)
                : base(at)
            {
            }
        }
    }

    /// <summary>
    /// The consent as text, two lines each ending with LF: the format line "covered-lot-greybox-consent 1", then the answer:
    /// "sending greybox-1 1796000000", "sharing 5a1f… share-1 1796000000" with the player's id, "not-sending greybox-1
    /// 1796000000" or "withdrawn 1796000000", the moment in whole seconds since 1970 UTC. Read is strict: anything else gives
    /// None, which the game treats as not asked, so the consent screen shows again and nothing is sent until the player
    /// answers.
    /// </summary>
    public static class PlayDataConsentText
    {
        private const string FormatLine = "covered-lot-greybox-consent 1";
        private const string SendingWord = "sending";
        private const string SharingWord = "sharing";
        private const string NotSendingWord = "not-sending";
        private const string WithdrawnWord = "withdrawn";

        public static string Write(PlayDataConsent consent)
        {
            string seconds = PlainDigits.Write(consent.At.UnixSeconds);
            string answer = consent switch
            {
                PlayDataConsent.Sending sending => string.Concat(SendingWord, " ", sending.Notice.Text, " ", seconds),
                PlayDataConsent.Sharing sharing => string.Join(" ", SharingWord, sharing.Player.Text, sharing.Notice.Text, seconds),
                PlayDataConsent.NotSending notSending => string.Concat(NotSendingWord, " ", notSending.Notice.Text, " ", seconds),
                PlayDataConsent.Withdrawn => string.Concat(WithdrawnWord, " ", seconds),
                _ => throw new ArgumentOutOfRangeException(nameof(consent), consent, "Unknown consent: the family is closed."),
            };
            return string.Concat(FormatLine, "\n", answer, "\n");
        }

        public static Option<PlayDataConsent> Read(string text)
        {
            string[] lines = text.Split('\n');
            bool isTwoLines = lines.Length == 3 && lines[0] == FormatLine && lines[2].Length == 0;
            return isTwoLines ? Answer(lines[1].Split(' ')) : Option.None<PlayDataConsent>();
        }

        private static Option<PlayDataConsent> Answer(string[] words) =>
            words switch
            {
                { Length: 3 } when words[0] == SendingWord => Choice(words[1], words[2], (notice, at) => new PlayDataConsent.Sending(notice, at)),
                { Length: 3 } when words[0] == NotSendingWord => Choice(words[1], words[2], (notice, at) => new PlayDataConsent.NotSending(notice, at)),
                { Length: 4 } when words[0] == SharingWord && TesterId.Parse(words[1]).TryGet(out TesterId player) =>
                    Choice(words[2], words[3], (notice, at) => new PlayDataConsent.Sharing(player, notice, at)),
                { Length: 2 } when words[0] == WithdrawnWord && Moment(words[1]).TryGet(out UtcInstant at) => Option.Some<PlayDataConsent>(new PlayDataConsent.Withdrawn(at)),
                _ => Option.None<PlayDataConsent>(),
            };

        private static Option<PlayDataConsent> Choice(string version, string seconds, Func<NoticeVersion, UtcInstant, PlayDataConsent> made) =>
            NoticeVersion.Parse(version).TryGet(out NoticeVersion notice) && Moment(seconds).TryGet(out UtcInstant at)
                ? Option.Some(made(notice, at))
                : Option.None<PlayDataConsent>();

        /// <summary>Whole seconds since 1970 as plain digits, or None.</summary>
        private static Option<UtcInstant> Moment(string digits) =>
            PlainDigits.Read(digits, long.MaxValue).TryGet(out long seconds) ? Option.Some(new UtcInstant(seconds)) : Option.None<UtcInstant>();
    }
}
