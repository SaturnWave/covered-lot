using CoveredLot.Core.Daily;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The UTC time as well as the phone knows it: the phone's own until the server's clock is known, then the phone's put
    /// right by the difference, ahead or behind, at every later reading; the last answer's correction stands; never before
    /// 1970.
    /// </summary>
    public sealed class CorrectedClockTests
    {
        private long _phone = 1_800_000_000L;

        [Fact]
        public void It_reads_as_the_phone_until_the_server_s_clock_is_known()
        {
            CorrectedClock clock = Clock();

            Assert.Equal(new UtcInstant(_phone), clock.Now);
        }

        [Theory]
        [InlineData(7_200L)]
        [InlineData(-86_400L)]
        public void It_goes_on_with_the_server_s_clock_once_told(long serverAhead)
        {
            CorrectedClock clock = Clock();

            clock.ServerSaid(new UtcInstant(_phone + serverAhead));
            _phone += 90;

            Assert.Equal(new UtcInstant(_phone + serverAhead), clock.Now);
        }

        [Fact]
        public void The_last_answer_s_clock_stands()
        {
            CorrectedClock clock = Clock();

            clock.ServerSaid(new UtcInstant(_phone + 500));
            clock.ServerSaid(new UtcInstant(_phone - 20));

            Assert.Equal(new UtcInstant(_phone - 20), clock.Now);
        }

        [Fact]
        public void It_never_reads_a_time_before_1970()
        {
            CorrectedClock clock = Clock();
            clock.ServerSaid(new UtcInstant(_phone - 1_000));

            _phone = 10;

            Assert.Equal(new UtcInstant(0), clock.Now);
        }

        private CorrectedClock Clock() => new(() => new UtcInstant(_phone));
    }
}
