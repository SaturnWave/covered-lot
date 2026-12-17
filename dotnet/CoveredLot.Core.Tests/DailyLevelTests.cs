using System.Globalization;
using CoveredLot.Core.Online;
using CoveredLot.Core.Tests.Support;
using CoveredLotCloud;
using PuzzleCore;
using PuzzleCore.Randomness;
using PuzzleCore.Records;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The Daily Lot's level names (Q182): a day's pack is "daily-jam-" and the day's key, and its one level is that pack's
    /// slot 0; the day's key reads back from that level's reference, and from no other level's; and only a real date,
    /// written yyyy-MM-dd, is a day's key, the same keys the module's DailyDay reads, leap years and all.
    /// </summary>
    public sealed class DailyLevelTests
    {
        [Fact]
        public void A_day_s_pack_and_level_are_named_after_the_day_s_key()
        {
            PackId pack = Pack("2026-12-17");

            Assert.Equal("daily-jam-2026-12-17", pack.ToString());
            Assert.Equal("daily-jam-2026-12-17-0000", Level(pack).Value);
        }

        [Fact]
        public void The_day_s_key_reads_back_from_its_level_s_reference()
        {
            Assert.Equal(Option.Some("2026-12-17"), DailyLevel.DayKeyOf(Reference("2026-12-17")));
        }

        [Fact]
        public void No_day_s_key_reads_from_another_slot_another_day_s_level_or_a_shipped_level()
        {
            LevelRef daily = Reference("2026-12-17");
            LevelId slotOne = LevelId.For(daily.Pack, new LevelIndex(1)).TryGet(out LevelId id) ? id : throw new XunitException("No slot 1.");
            LevelRef shipped = ShippedCatalogue.Listed()[0].Entry.Listing.TryGet(out CoveredLot.Core.Catalogue.LevelListing? listing)
                ? listing.Reference
                : throw new XunitException("Level 1 is not listed.");

            Assert.Equal(Option.None<string>(), DailyLevel.DayKeyOf(daily with { Level = slotOne }));
            Assert.Equal(Option.None<string>(), DailyLevel.DayKeyOf(daily with { Level = Level(Pack("2026-12-16")) }));
            Assert.Equal(Option.None<string>(), DailyLevel.DayKeyOf(shipped));
        }

        [Theory]
        [InlineData("daily-jam-2026-13-01")]
        [InlineData("daily-jam-2026-02-29")]
        [InlineData("daily-jam-2026-2-1")]
        [InlineData("daily-jam-26-12-17")]
        [InlineData("daily-jam-20261217")]
        [InlineData("daily-jam-2026-12-17-1")]
        [InlineData("daily-jam-")]
        [InlineData("daily-jams-2026-12-17")]
        [InlineData("weekly-jam-2026-12-17")]
        public void No_day_s_key_reads_from_slot_0_of_a_pack_that_is_not_a_day_s(string name)
        {
            PackId pack = PackId.Parse(name).TryGet(out PackId parsed) ? parsed : throw new XunitException(name + " is no pack id.");

            Assert.Equal(Option.None<string>(), DailyLevel.DayKeyOf(new LevelRef(pack, Level(pack), default)));
        }

        [Theory]
        [InlineData("2026-12-17")]
        [InlineData("2028-02-29")]
        [InlineData("2000-02-29")]
        [InlineData("2027-01-01")]
        [InlineData("0001-01-01")]
        [InlineData("9999-12-31")]
        public void A_real_date_written_yyyy_MM_dd_is_a_day_s_key(string text)
        {
            Assert.True(DailyLevel.IsDayKey(text));
            Assert.True(DailyLevel.PackOf(text).HasValue);
        }

        [Theory]
        [InlineData("")]
        [InlineData("2026-13-01")]
        [InlineData("2026-02-29")]
        [InlineData("1900-02-29")]
        [InlineData("0000-01-01")]
        [InlineData("2026-12-32")]
        [InlineData("2026-2-1")]
        [InlineData("26-12-17")]
        [InlineData("20261217")]
        [InlineData("2026/12/17")]
        [InlineData("2026-12-17 ")]
        [InlineData(" 2026-12-17")]
        [InlineData("2026-12-17T00:00")]
        [InlineData("+2026-12-17")]
        public void Any_other_text_is_no_day_s_key(string text)
        {
            Assert.False(DailyLevel.IsDayKey(text));
            Assert.False(DailyLevel.PackOf(text).HasValue);
        }

        [Fact]
        public void Core_reads_exactly_the_day_keys_the_module_s_DailyDay_reads()
        {
            foreach (int year in new[] { 0, 1, 4, 100, 400, 1900, 2000, 2024, 2026, 2027, 2028, 2100, 2400, 9999 })
            {
                for (int month = 0; month <= 13; month++)
                {
                    for (int day = 0; day <= 32; day++)
                    {
                        string key = year.ToString("0000", CultureInfo.InvariantCulture) + "-" + month.ToString("00", CultureInfo.InvariantCulture)
                            + "-" + day.ToString("00", CultureInfo.InvariantCulture);
                        Assert.True(DailyDay.Parse(key).HasValue == DailyLevel.IsDayKey(key), key + " is read differently.");
                    }
                }
            }
        }

        private static PackId Pack(string dayKey) =>
            DailyLevel.PackOf(dayKey).TryGet(out PackId pack) ? pack : throw new XunitException(dayKey + " names no pack.");

        private static LevelId Level(PackId pack) =>
            DailyLevel.LevelOf(pack).TryGet(out LevelId level) ? level : throw new XunitException(pack + " has no slot 0.");

        private static LevelRef Reference(string dayKey)
        {
            PackId pack = Pack(dayKey);
            return new LevelRef(pack, Level(pack), default);
        }
    }
}
