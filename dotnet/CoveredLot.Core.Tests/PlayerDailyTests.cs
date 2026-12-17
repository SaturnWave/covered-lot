using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A player's Daily Lot record: no day at first; a day opened, then counted with its result; stored with its days in
    /// order, and read back to the same record, each end by its name; opening a day twice, or counting a day that is not
    /// open, throws; and a stored value of another shape, or a win below its par, does not read.
    /// </summary>
    public sealed class PlayerDailyTests
    {
        public static TheoryData<string> OtherShapes => new()
        {
            "[]",
            "{\"v\":2,\"days\":{}}",
            "{\"v\":\"1\",\"days\":{}}",
            "{\"v\":1}",
            "{\"v\":1,\"days\":[]}",
            "{\"v\":1,\"days\":{},\"more\":1}",
            "{\"v\":1,\"days\":{\"2026-12-1\":{\"state\":\"opened\"}}}",
            "{\"v\":1,\"days\":{\"2026-02-30\":{\"state\":\"opened\"}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":\"opened\"}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":1}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"played\"}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"Opened\"}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"opened\",\"peak\":3}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"won\"}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"won\",\"peak\":5}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"won\",\"peak\":5,\"bays\":4}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"won\",\"peak\":5,\"par\":4,\"more\":1}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"failed\",\"peak\":-1,\"par\":4}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"failed\",\"peak\":\"5\",\"par\":4}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"failed\",\"peak\":5.5,\"par\":4}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"failed\",\"peak\":5,\"par\":2147483648}}}",
            "{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"won\",\"peak\":3,\"par\":4}}}",
        };

        [Fact]
        public void A_player_who_never_opened_an_attempt_has_no_day()
        {
            Assert.False(PlayerDaily.None.On(Day("2026-12-17")).HasValue);
            Assert.Equal("{\"v\":1,\"days\":{}}", Text(PlayerDaily.None));
        }

        [Fact]
        public void A_day_opened_then_counted_holds_its_result_and_the_days_are_stored_in_their_order()
        {
            PlayerDaily record = PlayerDaily.None.Opening(Day("2026-12-17")).Opening(Day("2026-12-16")).Counting(Day("2026-12-16"), Result(DailyEnd.Won, 5, 4));

            Assert.IsType<DailyAttempt.Opened>(Attempt(record, "2026-12-17"));
            DailyResult counted = Assert.IsType<DailyAttempt.Counted>(Attempt(record, "2026-12-16")).Result;
            Assert.Equal((DailyEnd.Won, 5, 4), (counted.End, counted.Peak.Bays.Value, counted.Par.Bays.Value));
            Assert.Equal("{\"v\":1,\"days\":{\"2026-12-16\":{\"state\":\"won\",\"peak\":5,\"par\":4},\"2026-12-17\":{\"state\":\"opened\"}}}", Text(record));
        }

        [Fact]
        public void A_stored_record_reads_back_to_the_same_record_with_each_end_by_its_name()
        {
            PlayerDaily record = PlayerDaily.None
                .Opening(Day("2026-12-14")).Counting(Day("2026-12-14"), Result(DailyEnd.Won, 4, 4))
                .Opening(Day("2026-12-15")).Counting(Day("2026-12-15"), Result(DailyEnd.Failed, 6, 4))
                .Opening(Day("2026-12-16")).Counting(Day("2026-12-16"), Result(DailyEnd.Conceded, 0, 3))
                .Opening(Day("2026-12-17"));

            PlayerDaily read = PlayerDaily.FromJson(JToken.Parse(Text(record)));

            Assert.Equal(Text(record), Text(read));
            Assert.Contains("\"2026-12-14\":{\"state\":\"won\",\"peak\":4,\"par\":4}", Text(read), StringComparison.Ordinal);
            Assert.Contains("\"2026-12-15\":{\"state\":\"failed\",\"peak\":6,\"par\":4}", Text(read), StringComparison.Ordinal);
            Assert.Contains("\"2026-12-16\":{\"state\":\"conceded\",\"peak\":0,\"par\":3}", Text(read), StringComparison.Ordinal);
            Assert.IsType<DailyAttempt.Opened>(Attempt(read, "2026-12-17"));
        }

        [Fact]
        public void Opening_a_day_already_opened_or_counted_throws()
        {
            PlayerDaily opened = PlayerDaily.None.Opening(Day("2026-12-17"));
            PlayerDaily counted = opened.Counting(Day("2026-12-17"), Result(DailyEnd.Failed, 5, 4));

            Assert.Throws<InvalidOperationException>(() => opened.Opening(Day("2026-12-17")));
            Assert.Throws<InvalidOperationException>(() => counted.Opening(Day("2026-12-17")));
        }

        [Fact]
        public void Counting_a_day_not_opened_or_already_counted_throws()
        {
            PlayerDaily counted = PlayerDaily.None.Opening(Day("2026-12-17")).Counting(Day("2026-12-17"), Result(DailyEnd.Failed, 5, 4));

            Assert.Throws<InvalidOperationException>(() => PlayerDaily.None.Counting(Day("2026-12-17"), Result(DailyEnd.Won, 4, 4)));
            Assert.Throws<InvalidOperationException>(() => counted.Counting(Day("2026-12-16"), Result(DailyEnd.Won, 4, 4)));
            Assert.Throws<InvalidOperationException>(() => counted.Counting(Day("2026-12-17"), Result(DailyEnd.Won, 4, 4)));
        }

        [Fact]
        public void Opening_and_counting_leave_the_record_they_start_from_as_it_was()
        {
            PlayerDaily opened = PlayerDaily.None.Opening(Day("2026-12-17"));

            _ = opened.Counting(Day("2026-12-17"), Result(DailyEnd.Won, 4, 4));
            _ = opened.Opening(Day("2026-12-18"));

            Assert.Equal("{\"v\":1,\"days\":{\"2026-12-17\":{\"state\":\"opened\"}}}", Text(opened));
            Assert.Equal("{\"v\":1,\"days\":{}}", Text(PlayerDaily.None));
        }

        [Theory]
        [MemberData(nameof(OtherShapes))]
        public void A_stored_value_of_another_shape_or_a_win_below_its_par_does_not_read(string stored)
        {
            Assert.Throws<FormatException>(() => PlayerDaily.FromJson(JToken.Parse(stored)));
        }

        private static DailyAttempt Attempt(PlayerDaily record, string day) =>
            record.On(Day(day)).TryGet(out DailyAttempt? attempt) ? attempt : throw new XunitException("The record holds no " + day + ".");

        private static DailyResult Result(DailyEnd end, int peak, int par) => new(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(par)));

        private static DailyDay Day(string key) => DailyDay.Parse(key).TryGet(out DailyDay day) ? day : throw new XunitException(key + " is no day.");

        private static string Text(PlayerDaily record) => record.ToJson().ToString(Formatting.None);
    }
}
