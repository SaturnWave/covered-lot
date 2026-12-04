using System;
using PuzzleCore;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// The player's answer on the consent screen (P12 item 8; design decision 5, Q92; texts/consent.md, P12-2): nothing is
    /// logged, kept or sent until it is <see cref="Sending"/>. An answer keeps the moment, by the phone's clock, and a
    /// choice keeps the notice's version it was made under. A phone that keeps no answer has not been asked. Closed set.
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

        /// <summary>"Play without sending", under the notice of this version: nothing starts (P12-3).</summary>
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
    /// "sending greybox-1 1796000000", "not-sending greybox-1 1796000000" or "withdrawn 1796000000", the moment in whole
    /// seconds since 1970 UTC. Read is strict: anything else gives None, which the game treats as not asked, so the consent
    /// screen shows again and nothing is sent until the player answers.
    /// </summary>
    public static class PlayDataConsentText
    {
        private const string FormatLine = "covered-lot-greybox-consent 1";
        private const string SendingWord = "sending";
        private const string NotSendingWord = "not-sending";
        private const string WithdrawnWord = "withdrawn";

        public static string Write(PlayDataConsent consent)
        {
            string seconds = PlainDigits.Write(consent.At.UnixSeconds);
            string answer = consent switch
            {
                PlayDataConsent.Sending sending => string.Concat(SendingWord, " ", sending.Notice.Text, " ", seconds),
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
                { Length: 3 } when words[0] == SendingWord => Choice(words, (notice, at) => new PlayDataConsent.Sending(notice, at)),
                { Length: 3 } when words[0] == NotSendingWord => Choice(words, (notice, at) => new PlayDataConsent.NotSending(notice, at)),
                { Length: 2 } when words[0] == WithdrawnWord && Moment(words[1]).TryGet(out UtcInstant at) => Option.Some<PlayDataConsent>(new PlayDataConsent.Withdrawn(at)),
                _ => Option.None<PlayDataConsent>(),
            };

        private static Option<PlayDataConsent> Choice(string[] words, Func<NoticeVersion, UtcInstant, PlayDataConsent> made) =>
            NoticeVersion.Parse(words[1]).TryGet(out NoticeVersion notice) && Moment(words[2]).TryGet(out UtcInstant at)
                ? Option.Some(made(notice, at))
                : Option.None<PlayDataConsent>();

        /// <summary>Whole seconds since 1970 as plain digits, or None.</summary>
        private static Option<UtcInstant> Moment(string digits) =>
            PlainDigits.Read(digits, long.MaxValue).TryGet(out long seconds) ? Option.Some(new UtcInstant(seconds)) : Option.None<UtcInstant>();
    }
}
