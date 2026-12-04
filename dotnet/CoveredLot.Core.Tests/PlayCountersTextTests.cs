using CoveredLot.Core.Data;
using SharedClient;
using Xunit;
using static CoveredLot.Core.Tests.Support.PlayDataSamples;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The game-session counts as the game keeps them in a file (P12 item 8): every count written in its line and read
    /// back as it was, and anything but that form read as none, so the game counts afresh.
    /// </summary>
    public sealed class PlayCountersTextTests
    {
        /// <summary>The counts below: day 20787 is the UTC day of Start (1796000000 s).</summary>
        private const string InTheBackground =
            "covered-lot-greybox-counters 1\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n";

        [Fact]
        public void The_counts_are_written_line_by_line_and_read_back()
        {
            PlayCounters counters = PlayCounters.FirstLaunch(At(0)).FailScreenShown(At(10)).RewardedAdWatched(At(20)).Backgrounded(At(30));

            PlayCounters read = Parsed(PlayCountersText.Read(PlayCountersText.Write(counters)));

            Assert.Equal(InTheBackground, PlayCountersText.Write(counters));
            Assert.Equal(InTheBackground, PlayCountersText.Write(read));
            Assert.Equal(counters.Session, read.Session);
            Assert.Equal(counters.BackgroundSince, read.BackgroundSince);
            Assert.Equal(counters.LastEventAt, read.LastEventAt);
            Assert.Equal(counters.FailScreensThisSession, read.FailScreensThisSession);
            Assert.Equal(counters.RewardedAdsThisSession, read.RewardedAdsThisSession);
            Assert.Equal(counters.RewardedAdsOfDay, read.RewardedAdsOfDay);
        }

        [Fact]
        public void The_latest_session_the_text_holds_leaves_a_number_for_the_next()
        {
            string latest = "covered-lot-greybox-counters 1\nsession 2147483646\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n";

            PlayCounters read = Parsed(PlayCountersText.Read(latest));

            Assert.Equal(int.MaxValue - 1, PlayCountersText.MostSessions);
            Assert.Equal(int.MaxValue, read.Session.Next.Value);
        }

        [Fact]
        public void Counts_in_the_foreground_have_no_background_moment()
        {
            PlayCounters counters = PlayCounters.FirstLaunch(At(0)).Backgrounded(At(10)).Foregrounded(At(4_000));

            string text = PlayCountersText.Write(counters);

            Assert.Equal("covered-lot-greybox-counters 1\nsession 2\nbackground none\nlast-event 1796004000\nfail-screens 0\nads-session 0\nads-day 20787 0\n", text);
            Assert.False(Parsed(PlayCountersText.Read(text)).BackgroundSince.HasValue);
        }

        [Theory]
        [InlineData("")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1")]
        [InlineData("covered-lot-greybox-counters 2\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 0\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 01\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 2147483648\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 2147483647\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground None\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground -5\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nlast-event 1796000030\nbackground 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 2147483648\nads-session 1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session -1\nads-day 20787 1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787  1\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\nads-day 20787 1\n\n")]
        [InlineData("covered-lot-greybox-counters 1\nsession 1\nbackground 1796000030\nlast-event 1796000030\nfail-screens 1\nads-session 1\n")]
        public void Anything_else_reads_as_none(string text)
        {
            Assert.False(PlayCountersText.Read(text).HasValue);
        }
    }
}
