using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// A day's figures in parts (Q185). The parts are numbered 0 to 7, and the part after the last is the first. A month's
    /// parts are kept in one custom item, test-daily-figures-2026-12, with one key for each day and part, 2026-12-18_0 to
    /// 2026-12-18_7; a key reads back to its day and part, and no other text reads as one. A call adds its opened attempt or
    /// its result to one part and answers with every part added up, leaving the parts it read as they were; a result when
    /// the day's figures have no open attempt throws, whichever part it names; and a day's figures are read in eight parts.
    /// </summary>
    public sealed class FiguresPartsTests
    {
        private static readonly DailyDay Day = DailyDayTests.Day("2026-12-18");

        [Fact]
        public void The_parts_are_numbered_0_to_7_and_the_part_after_the_last_is_the_first()
        {
            Assert.Equal(Enumerable.Range(0, 8), FiguresPartNumber.All.Select(part => part.Value));
            Assert.Throws<ArgumentOutOfRangeException>(() => FiguresPartNumber.Of(8));
            Assert.Throws<ArgumentOutOfRangeException>(() => FiguresPartNumber.Of(-1));
            Assert.Equal(Part(0), Part(7).Plus(1));
            Assert.Equal(Part(2), Part(5).Plus(5));
            Assert.Equal(Part(7), Part(0).Plus(-1));
        }

        [Fact]
        public void A_month_s_parts_are_kept_in_one_custom_item_with_one_key_for_each_day_and_part()
        {
            Assert.Equal("test-daily-figures-2026-12", FiguresParts.CustomIdOf(Day));
            Assert.Equal("test-daily-figures-2027-01", FiguresParts.CustomIdOf(DailyDayTests.Day("2027-01-01")));
            Assert.Equal("2026-12-18_3", FiguresParts.KeyOf(Day, Part(3)));
            Assert.Equal(Enumerable.Range(0, 8).Select(part => "2026-12-18_" + part.ToString(CultureInfo.InvariantCulture)), FiguresParts.KeysOf(Day));
        }

        [Fact]
        public void A_part_s_key_reads_back_to_its_day_and_part()
        {
            foreach (FiguresPartNumber part in FiguresPartNumber.All)
            {
                Assert.True(FiguresParts.ParseKey(FiguresParts.KeyOf(Day, part)).TryGet(out (DailyDay Day, FiguresPartNumber Part) named));
                Assert.Equal((Day, part), named);
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData("_3")]
        [InlineData("2026-12-18")]
        [InlineData("2026-12-18_")]
        [InlineData("2026-12-18_8")]
        [InlineData("2026-12-18_-1")]
        [InlineData("2026-12-18_03")]
        [InlineData("2026-12-18_ 3")]
        [InlineData("2026-12-18_3_4")]
        [InlineData("2026-12-18-3")]
        [InlineData("2026-12-32_3")]
        [InlineData("2026-12-8_3")]
        public void No_other_text_reads_as_a_part_s_key(string key) => Assert.False(FiguresParts.ParseKey(key).HasValue);

        [Fact]
        public void A_call_adds_its_opened_attempt_or_its_result_to_its_part_and_answers_with_every_part_added_up()
        {
            FiguresParts parts = PartsOf(
                (0, "{\"v\":1,\"opened\":2,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}"),
                (5, "{\"v\":1,\"opened\":0,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}"));

            FiguresPart opened = parts.OpeningIn(Part(5));
            FiguresPart counted = parts.CountingIn(Part(0), Result(DailyEnd.Conceded, 2));

            Assert.Equal("{\"v\":1,\"opened\":1,\"won\":1,\"failed\":0,\"conceded\":0,\"peaks\":{\"4\":1}}", Text(opened));
            Assert.Equal("{\"v\":1,\"opened\":2,\"won\":0,\"failed\":0,\"conceded\":1,\"peaks\":{}}", Text(counted));
            Assert.Equal((3, 1, 0, 0), Counts(parts.FiguresWith(Part(5), opened)));
            Assert.Equal((2, 1, 0, 1), Counts(parts.FiguresWith(Part(0), counted)));
            Assert.Equal((2, 1, 0, 0), Counts(parts.Figures));
        }

        [Fact]
        public void A_result_when_the_day_s_figures_have_no_open_attempt_throws_whichever_part_it_names()
        {
            FiguresParts ended = PartsOf(
                (0, "{\"v\":1,\"opened\":1,\"won\":0,\"failed\":0,\"conceded\":0,\"peaks\":{}}"),
                (6, "{\"v\":1,\"opened\":0,\"won\":0,\"failed\":1,\"conceded\":0,\"peaks\":{}}"));

            Assert.Throws<InvalidOperationException>(() => ended.CountingIn(Part(0), Result(DailyEnd.Won, 4)));
            Assert.Throws<InvalidOperationException>(() => ended.CountingIn(Part(3), Result(DailyEnd.Won, 4)));
        }

        [Fact]
        public void A_day_s_figures_are_read_in_eight_parts()
        {
            Assert.Throws<ArgumentException>(() => new FiguresParts(Enumerable.Repeat(new Stored<FiguresPart>(FiguresPart.Zero, "1"), 7).ToList()));
            Assert.Throws<ArgumentException>(() => new FiguresParts(Enumerable.Repeat(new Stored<FiguresPart>(FiguresPart.Zero, "1"), 9).ToList()));
        }

        /// <summary>A day's parts as read, all zero but the ones given by their numbers.</summary>
        private static FiguresParts PartsOf(params (int Part, string Stored)[] given)
        {
            var parts = new List<Stored<FiguresPart>>();
            foreach (FiguresPartNumber part in FiguresPartNumber.All)
            {
                FiguresPart value = given.Where(entry => entry.Part == part.Value).Select(entry => FiguresPart.FromJson(JToken.Parse(entry.Stored))).SingleOrDefault()
                    ?? FiguresPart.Zero;
                parts.Add(new Stored<FiguresPart>(value, part.ToString()));
            }

            return new FiguresParts(parts);
        }

        private static FiguresPartNumber Part(int value) => FiguresPartNumber.Of(value);

        /// <summary>A result on a board whose par is 4 bays, at the peak.</summary>
        private static DailyResult Result(DailyEnd end, int peak) => new(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(4)));

        private static (int Opened, int Won, int Failed, int Conceded) Counts(DailyFigures figures) =>
            (figures.Opened, figures.Won, figures.Failed, figures.Conceded);

        private static string Text(FiguresPart part) => part.ToJson().ToString(Formatting.None);
    }
}
