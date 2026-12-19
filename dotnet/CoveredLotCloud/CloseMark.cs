using Newtonsoft.Json.Linq;

namespace CoveredLotCloud
{
    /// <summary>
    /// The hourly cleanup's mark in a final period's join item (<see cref="LeagueCleanup"/>): the first group of the period
    /// that the cleanup has not closed yet, under the key <see cref="Key"/> beside the join count's parts.
    /// <c>{"v":1,"group":12}</c>. The item goes, mark and all, once every group of the period has closed.
    /// </summary>
    public sealed record CloseMark(int Group)
    {
        /// <summary>The mark's key in the period's join item.</summary>
        public const string Key = "next-group";

        private const string GroupField = "group";

        private const int FieldCount = 2;

        private const string What = "The cleanup's mark";

        /// <summary>The mark before the cleanup's first close in the period: group 0.</summary>
        public static CloseMark First { get; } = new(0);

        /// <summary>The mark once the cleanup has closed this group.</summary>
        public CloseMark Past() => new(Group + 1);

        public JObject ToJson() => new() { [StoredJson.VersionField] = StoredJson.Version, [GroupField] = Group };

        /// <summary>Reads a stored mark. Throws <see cref="System.FormatException"/> for any other shape than <see cref="ToJson"/> writes.</summary>
        public static CloseMark FromJson(JToken stored) =>
            new(StoredJson.CountIn(StoredJson.ObjectOf(stored, FieldCount, What), GroupField, int.MaxValue, What));
    }
}
