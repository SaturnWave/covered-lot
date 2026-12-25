using System;
using CoveredLot.Core.Data;
using PuzzleCore;
using SharedClient;
using SharedClient.Analytics;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The player's answer on the consent screen as the game keeps it (P12 item 8, P12-2): each answer with its moment and,
    /// for a choice, the notice's version; written as two lines and read back strictly, anything else read as no answer.
    /// </summary>
    public sealed class PlayDataConsentTests
    {
        private static readonly UtcInstant At = new UtcInstant(1_796_000_000);
        private static readonly TesterId Player = TesterId.Parse("5a1f-7").TryGet(out TesterId player) ? player : throw new XunitException("no id");
        private static readonly NoticeVersion Greybox = NoticeVersion.Parse("greybox-1").TryGet(out NoticeVersion notice) ? notice : throw new XunitException("no notice");

        [Fact]
        public void Each_answer_is_written_as_two_lines_and_read_back()
        {
            AssertRoundTrip(new PlayDataConsent.Sending(Greybox, At), "covered-lot-greybox-consent 1\nsending greybox-1 1796000000\n");
            AssertRoundTrip(new PlayDataConsent.Sharing(Player, Greybox, At), "covered-lot-greybox-consent 1\nsharing 5a1f-7 greybox-1 1796000000\n");
            AssertRoundTrip(new PlayDataConsent.NotSending(Greybox, At), "covered-lot-greybox-consent 1\nnot-sending greybox-1 1796000000\n");
            AssertRoundTrip(new PlayDataConsent.Withdrawn(new UtcInstant(0)), "covered-lot-greybox-consent 1\nwithdrawn 0\n");
        }

        [Theory]
        [InlineData("")]
        [InlineData("covered-lot-greybox-consent 1\n")]
        [InlineData("covered-lot-greybox-consent 2\nsending greybox-1 1796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending greybox-1 1796000000")]
        [InlineData("covered-lot-greybox-consent 1\nsending greybox-1 1796000000\n\n")]
        [InlineData("covered-lot-greybox-consent 1\r\nsending greybox-1 1796000000\r\n")]
        [InlineData("covered-lot-greybox-consent 1\nSending greybox-1 1796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending greybox-1\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending greybox+1 1796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending greybox-1 01796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending greybox-1 -5\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending greybox-1 +5\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending greybox-1 9223372036854775808\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending  greybox-1 1796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nwithdrawn greybox-1 1796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nwithdrawn\n")]
        [InlineData("covered-lot-greybox-consent 1\nsharing greybox-1 1796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nsharing 5a1f+7 greybox-1 1796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nsending 5a1f-7 greybox-1 1796000000\n")]
        [InlineData("covered-lot-greybox-consent 1\nnot-asked\n")]
        public void Anything_else_reads_as_no_answer(string text)
        {
            Assert.False(PlayDataConsentText.Read(text).HasValue);
        }

        [Fact]
        public void The_longest_moment_reads_back()
        {
            var latest = new PlayDataConsent.Withdrawn(new UtcInstant(long.MaxValue));

            AssertRoundTrip(latest, "covered-lot-greybox-consent 1\nwithdrawn 9223372036854775807\n");
        }

        [Fact]
        public void A_choice_names_its_notice()
        {
            Assert.Throws<ArgumentException>(() => new PlayDataConsent.Sending(default, At));
            Assert.Throws<ArgumentException>(() => new PlayDataConsent.NotSending(default, At));
        }

        private static void AssertRoundTrip(PlayDataConsent consent, string text)
        {
            Assert.Equal(text, PlayDataConsentText.Write(consent));
            PlayDataConsent read = PlayDataConsentText.Read(text).TryGet(out PlayDataConsent? back) ? back : throw new XunitException("No answer read from: " + text);
            Assert.Equal(consent.GetType(), read.GetType());
            Assert.Equal(consent.At, read.At);
            Assert.Equal(text, PlayDataConsentText.Write(read));
        }
    }
}
