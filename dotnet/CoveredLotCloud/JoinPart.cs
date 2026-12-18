using Newtonsoft.Json.Linq;

namespace CoveredLotCloud
{
    /// <summary>A part of a period's join count (<see cref="JoinParts"/>): how many arrivals it counted. <c>{"v":1,"joined":17}</c>.</summary>
    public sealed record JoinPart(int Joined)
    {
        private const string JoinedField = "joined";

        private const int FieldCount = 2;

        private const string What = "A part of a join count";

        /// <summary>A part no call has written yet.</summary>
        public static JoinPart Zero { get; } = new(0);

        public JoinPart WithOneMore() => new(Joined + 1);

        public JObject ToJson() => new() { [LeagueJson.VersionField] = LeagueJson.Version, [JoinedField] = Joined };

        /// <summary>Reads a stored part. Throws <see cref="System.FormatException"/> for any other shape than <see cref="ToJson"/> writes.</summary>
        public static JoinPart FromJson(JToken stored) =>
            new(LeagueJson.CountIn(LeagueJson.ObjectOf(stored, FieldCount, What), JoinedField, int.MaxValue, What));
    }
}
