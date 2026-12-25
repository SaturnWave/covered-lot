using CoveredLot.Core.Data;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>The address of Unity's statistics, and what the status of an answer says of the events that were sent.</summary>
    public sealed class StatisticsCallTests
    {
        [Fact]
        public void The_address_is_the_projects_in_production()
        {
            Assert.Equal(
                "https://collect.analytics.unity3d.com/api/analytics/collect/v1/projects/the-project/environments/production",
                StatisticsCall.AddressIn("the-project"));
        }

        [Theory]
        [InlineData(200, StatisticsAnswer.Taken)]
        [InlineData(204, StatisticsAnswer.Taken)]
        [InlineData(299, StatisticsAnswer.Taken)]
        [InlineData(301, StatisticsAnswer.Refused)]
        [InlineData(400, StatisticsAnswer.NotUnderstood)]
        [InlineData(401, StatisticsAnswer.Refused)]
        [InlineData(404, StatisticsAnswer.Refused)]
        [InlineData(429, StatisticsAnswer.Refused)]
        [InlineData(500, StatisticsAnswer.NoAnswer)]
        [InlineData(503, StatisticsAnswer.NoAnswer)]
        public void Only_a_body_they_cannot_read_is_never_sent_again(long status, StatisticsAnswer answer)
        {
            Assert.Equal(answer, StatisticsCall.AnswerOf(status));
        }
    }
}
