using Newtonsoft.Json.Linq;

namespace CoveredLotCloud
{
    /// <summary>
    /// A part of the duels' pool's count (<see cref="DuelPoolCount"/>): how many slots it has handed out, each of the
    /// slots that are its own (<see cref="DuelSlot.Of"/>). <c>{"v":1,"taken":3}</c>.
    /// </summary>
    public sealed record DuelPoolPart(int Taken)
    {
        private const string TakenField = "taken";

        private const int FieldCount = 2;

        private const string What = "A part of the duels' pool's count";

        /// <summary>A part that has handed out no slot, as the pool tool writes each part when it makes the pool.</summary>
        public static DuelPoolPart Zero { get; } = new(0);

        public DuelPoolPart WithOneMore() => new(checked(Taken + 1));

        public JObject ToJson() => new() { [StoredJson.VersionField] = StoredJson.Version, [TakenField] = Taken };

        /// <summary>Reads a stored part. Throws <see cref="System.FormatException"/> for any other shape than <see cref="ToJson"/> writes.</summary>
        public static DuelPoolPart FromJson(JToken stored) =>
            new(StoredJson.CountIn(StoredJson.ObjectOf(stored, FieldCount, What), TakenField, int.MaxValue, What));
    }
}
