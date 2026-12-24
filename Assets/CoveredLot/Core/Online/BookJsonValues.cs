using PuzzleCore;
using PuzzleCore.Json;
using SharedClient;

namespace CoveredLot.Core.Online
{
    internal static partial class BookJson
    {
        /// <summary>A player's generated name as the server's answers write it: its two numbers.</summary>
        internal static JsonArray NameOf(LeagueName name) => new(new JsonValue[] { new JsonInteger(name.First), new JsonInteger(name.Second) });

        /// <summary>
        /// Whether the optional member reads: absent, as None, or a moment in seconds since 1970-01-01 UTC; false after reporting
        /// why not.
        /// </summary>
        internal static bool OptionalMomentIn(JsonFields fields, string member, out Option<UtcInstant> moment)
        {
            moment = Option.None<UtcInstant>();
            if (fields.Optional(member) == null)
            {
                return true;
            }

            if (!(fields.RequiredInteger(member, 0, long.MaxValue) is long seconds))
            {
                return false;
            }

            moment = Option.Some(new UtcInstant(seconds));
            return true;
        }
    }
}
