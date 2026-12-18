using System;
using System.Globalization;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// A player's league record as a read of their Protected items found it: the record, when the read answered 200 with one
    /// the module's own reader takes, and what was seen, for a failure's line: the record as stored, or why there is none.
    /// </summary>
    public sealed record RecordRead(Option<LeagueRecord> Record, string Seen)
    {
        /// <summary>The record in the answer of a read of a player's Protected items.</summary>
        public static RecordRead In(Reply items)
        {
            if (items.Status != HttpStatusCode.OK)
            {
                return None("the read answered " + ((int)items.Status).ToString(CultureInfo.InvariantCulture));
            }

            if (items.ItemValue(LeagueRecord.Key) is not JToken stored)
            {
                return None("no " + LeagueRecord.Key + " item");
            }

            try
            {
                return new RecordRead(Option.Some(LeagueRecord.FromJson(stored)), stored.ToString(Formatting.None));
            }
            catch (FormatException refused)
            {
                return None("a record the module's reader refuses: " + refused.Message);
            }
        }

        private static RecordRead None(string seen) => new(Option.None<LeagueRecord>(), seen);
    }
}
