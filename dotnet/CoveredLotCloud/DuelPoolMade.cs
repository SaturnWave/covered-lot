using Newtonsoft.Json.Linq;

namespace CoveredLotCloud
{
    /// <summary>
    /// How many slots of the duels' pool the pool tool has made: the slots from 0 up to this number, which they never
    /// reach. The tool raises it only once the new slots' boards are written and read back, so the count never hands out
    /// a slot before its board is there. <c>{"v":1,"slots":300}</c>.
    /// </summary>
    public sealed record DuelPoolMade(int Slots)
    {
        private const string SlotsField = "slots";

        private const int FieldCount = 2;

        private const string What = "The duels' pool's slots made";

        public JObject ToJson() => new() { [StoredJson.VersionField] = StoredJson.Version, [SlotsField] = Slots };

        /// <summary>Reads the stored value. Throws <see cref="System.FormatException"/> for any other shape than <see cref="ToJson"/> writes.</summary>
        public static DuelPoolMade FromJson(JToken stored) =>
            new(StoredJson.CountIn(StoredJson.ObjectOf(stored, FieldCount, What), SlotsField, int.MaxValue, What));
    }
}
