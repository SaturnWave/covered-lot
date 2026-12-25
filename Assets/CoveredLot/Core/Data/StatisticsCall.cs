namespace CoveredLot.Core.Data
{
    /// <summary>
    /// How events reach Unity's statistics over the web (Q112): posted as JSON to the address of the game's project, which asks
    /// for no sign-in and no key.
    /// </summary>
    public static class StatisticsCall
    {
        /// <summary>The project's one environment (U30).</summary>
        private const string Environment = "production";

        public static string AddressIn(string projectId) =>
            "https://collect.analytics.unity3d.com/api/analytics/collect/v1/projects/" + projectId + "/environments/" + Environment;

        /// <summary>What an answer of this HTTP status makes of the events.</summary>
        public static StatisticsAnswer AnswerOf(long status) => status switch
        {
            >= 200 and < 300 => StatisticsAnswer.Taken,
            400 => StatisticsAnswer.NotUnderstood,
            >= 500 => StatisticsAnswer.NoAnswer,
            _ => StatisticsAnswer.Refused,
        };
    }
}
