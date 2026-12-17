using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud.Pool
{
    /// <summary>One item of a custom item's page: its key and its stored value.</summary>
    public sealed record CustomItem(string Key, JToken Value);

    /// <summary>
    /// One page of the items of a custom item, as the UGS tool's <c>cloud-save data custom get --json</c> prints it:
    /// <c>{"Items":[{"key":"…","value":…,"writeLock":"…","modified":{"date":"…"},"created":{"date":"…"}}],"Next":null}</c>
    /// (the page's members are capitalised, an item's are not). <see cref="Next"/> is the key to pass as
    /// <c>--after</c> for the next page, or none on the last page. Only the members this tool uses are read.
    /// </summary>
    public sealed record CustomItemPage(IReadOnlyList<CustomItem> Items, Option<string> Next)
    {
        // The members of the UGS tool's output, which only happen to share names with this record's.
        private const string ItemsMember = "Items";
        private const string NextMember = "Next";
        private const string KeyMember = "key";
        private const string ValueMember = "value";

        /// <summary>
        /// Reads the UGS tool's output. Throws <see cref="FormatException"/> when it is not a page of that shape; the message
        /// quotes none of it. Strings stay strings: a day's key such as "2026-12-17" is not read as a date.
        /// </summary>
        public static CustomItemPage Read(string output)
        {
            JToken page;
            try
            {
                using var reader = new JsonTextReader(new StringReader(output)) { DateParseHandling = DateParseHandling.None };
                page = JToken.ReadFrom(reader);
                if (reader.Read())
                {
                    throw new FormatException("The UGS tool's page of items has text after its JSON.");
                }
            }
            catch (JsonReaderException unreadable)
            {
                throw new FormatException("The UGS tool's page of items is not JSON.", unreadable);
            }

            if (!(page is JObject members) || !(members[ItemsMember] is JArray items) || !(members[NextMember] is JValue next)
                || !(next.Type == JTokenType.Null || next.Type == JTokenType.String))
            {
                throw new FormatException("The UGS tool's page of items has no Items array and Next member.");
            }

            var read = new List<CustomItem>();
            foreach (JToken item in items)
            {
                if (!(item is JObject fields) || !(fields[KeyMember] is JValue { Type: JTokenType.String, Value: string key })
                    || !(fields[ValueMember] is JToken value))
                {
                    throw new FormatException("An item of the UGS tool's page has no key and value.");
                }

                read.Add(new CustomItem(key, value));
            }

            return new CustomItemPage(read, next.Value is string after && after.Length > 0 ? Option.Some(after) : Option.None<string>());
        }
    }
}
