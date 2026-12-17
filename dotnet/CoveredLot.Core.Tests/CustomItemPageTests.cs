using System;
using CoveredLotCloud.Pool;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A page of a custom item's items as the UGS tool prints it (the Daily Lot's pool tool): each item's key and value are
    /// read, and a string that looks like a date stays the string it is; the next page's cursor is read when there is one;
    /// and output of another shape does not read, with a message that quotes none of it.
    /// </summary>
    public sealed class CustomItemPageTests
    {
        [Fact]
        public void A_page_reads_each_item_s_key_and_value_and_a_date_like_string_stays_a_string()
        {
            CustomItemPage page = CustomItemPage.Read(
                "{\"Items\":[{\"key\":\"2026-12-17\",\"value\":{\"v\":1,\"at\":\"2026-12-17T10:00:00Z\"},\"writeLock\":\"a1\","
                + "\"modified\":{\"date\":\"2026-12-17T10:00:00Z\"},\"created\":{\"date\":\"2026-12-17T10:00:00Z\"}},"
                + "{\"key\":\"2026-12-18\",\"value\":\"2026-12-18\"}],\"Next\":null}");

            Assert.Equal(new[] { "2026-12-17", "2026-12-18" }, new[] { page.Items[0].Key, page.Items[1].Key });
            JToken at = page.Items[0].Value["at"]!;
            Assert.Equal(JTokenType.String, at.Type);
            Assert.Equal("2026-12-17T10:00:00Z", (string?)at);
            Assert.Equal(JTokenType.String, page.Items[1].Value.Type);
            Assert.Equal(Option.None<string>(), page.After);
        }

        [Theory]
        [InlineData("/v1/data/projects/p/environments/e/custom/test-daily-pool/private/items?after=2027-01-05", "2027-01-05")]
        [InlineData("/v1/data/projects/p/environments/e/custom/test-daily-pool/private/items?limit=20&after=2027-01-05", "2027-01-05")]
        [InlineData("/v1/items?after=a%2Fb%20c&limit=20", "a/b c")]
        public void The_key_to_start_the_next_page_after_is_the_after_of_the_next_page_s_link(string link, string after)
        {
            CustomItemPage page = CustomItemPage.Read("{\"Items\": [], \"Next\": \"" + link + "\"}\r\n");

            Assert.Empty(page.Items);
            Assert.Equal(Option.Some(after), page.After);
        }

        [Fact]
        public void A_page_with_no_link_or_an_empty_one_is_the_last()
        {
            Assert.Equal(Option.None<string>(), CustomItemPage.Read("{\"Items\":[],\"Next\":null}").After);
            Assert.Equal(Option.None<string>(), CustomItemPage.Read("{\"Items\":[],\"Next\":\"\"}").After);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("{\"Items\":[],\"Next\":null} {}")]
        [InlineData("{\"Items\":[],\"Next\":null} more")]
        [InlineData("{\"Next\":null}")]
        [InlineData("{\"Items\":[]}")]
        [InlineData("{\"Items\":{},\"Next\":null}")]
        [InlineData("{\"Items\":[],\"Next\":3}")]
        [InlineData("{\"Items\":[3],\"Next\":null}")]
        [InlineData("{\"Items\":[{\"value\":\"secret-board\"}],\"Next\":null}")]
        [InlineData("{\"Items\":[{\"key\":3,\"value\":\"secret-board\"}],\"Next\":null}")]
        [InlineData("{\"Items\":[{\"key\":\"2026-12-17\"}],\"Next\":null}")]
        [InlineData("{\"Items\":[{\"Key\":\"2026-12-17\",\"Value\":\"secret-board\"}],\"Next\":null}")]
        [InlineData("{\"items\":[],\"next\":null}")]
        [InlineData("{\"Items\":[],\"Next\":\"2026-12-17\"}")]
        [InlineData("{\"Items\":[],\"Next\":\"/v1/items?limit=20\"}")]
        [InlineData("{\"Items\":[],\"Next\":\"/v1/items?after=\"}")]
        [InlineData("{\"Items\":[],\"Next\":\"/v1/items?before=2026-12-17\"}")]
        public void Output_of_another_shape_does_not_read_and_the_message_quotes_none_of_it(string output)
        {
            FormatException refused = Assert.Throws<FormatException>(() => CustomItemPage.Read(output));

            Assert.DoesNotContain("secret-board", refused.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("2026-12-17", refused.Message, StringComparison.Ordinal);
        }
    }
}
