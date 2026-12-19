using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLotCloud;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The duels' pool's count (docs/duel-server.md section 1): a part and the slots made are stored as their version and
    /// their number, and nothing else reads; each part has left the slots that are its own below the slots made, a take
    /// that meets a part with none left goes on round to the next part that has one, and a count whose part handed out a
    /// slot never made does not read.
    /// </summary>
    public sealed class DuelPoolCountTests
    {
        /// <summary>The ways a stored part or slots made can be of another shape, each made from a good value.</summary>
        private static readonly IReadOnlyDictionary<string, Func<JObject, JToken>> StoredCases = new Dictionary<string, Func<JObject, JToken>>
        {
            ["an array"] = _ => new JArray(),
            ["a number"] = _ => new JValue(3),
            ["no version"] = good => Without(good, "v"),
            ["version 2"] = good => With(good, "v", 2),
            ["no number"] = good => Without(good, Field(good)),
            ["the number as text"] = good => With(good, Field(good), "3"),
            ["a negative number"] = good => With(good, Field(good), -1),
            ["a fractional number"] = good => With(good, Field(good), 2.5),
            ["a number over the largest int"] = good => With(good, Field(good), (long)int.MaxValue + 1),
            ["an extra field"] = good => With(good, "slot", 4),
        };

        public static TheoryData<string> StoredCaseNames => new(StoredCases.Keys.OrderBy(name => name, StringComparer.Ordinal));

        [Fact]
        public void A_part_and_the_slots_made_are_stored_as_their_version_and_their_number_and_read_back()
        {
            Assert.Equal("{\"v\":1,\"taken\":3}", new DuelPoolPart(3).ToJson().ToString(Formatting.None));
            Assert.Equal("{\"v\":1,\"slots\":300}", new DuelPoolMade(300).ToJson().ToString(Formatting.None));
            Assert.Equal(new DuelPoolPart(3), DuelPoolPart.FromJson(JToken.Parse("{\"v\":1,\"taken\":3}")));
            Assert.Equal(new DuelPoolMade(300), DuelPoolMade.FromJson(JToken.Parse("{\"v\":1,\"slots\":300}")));
            Assert.Equal(new DuelPoolPart(4), new DuelPoolPart(3).WithOneMore());
            Assert.Equal(0, DuelPoolPart.Zero.Taken);
        }

        [Theory]
        [MemberData(nameof(StoredCaseNames))]
        public void A_stored_part_or_slots_made_of_another_shape_does_not_read(string name)
        {
            Assert.Throws<FormatException>(() => DuelPoolPart.FromJson(StoredCases[name](new DuelPoolPart(3).ToJson())));
            Assert.Throws<FormatException>(() => DuelPoolMade.FromJson(StoredCases[name](new DuelPoolMade(300).ToJson())));
        }

        [Fact]
        public void Each_part_has_left_the_slots_that_are_its_own_below_the_slots_made()
        {
            DuelPoolCount fresh = CountOf(20);
            DuelPoolCount twoTaken = CountOf(20, (0, 2));

            Assert.Equal(20, fresh.Left);
            Assert.Equal(new DuelSlot(3), fresh.NextOf(Part(3)));
            Assert.Equal(18, twoTaken.Left);
            Assert.Equal(new DuelSlot(16), twoTaken.NextOf(Part(0)));
        }

        [Fact]
        public void A_part_with_no_slot_left_sends_a_take_round_to_the_next_part_that_has_one()
        {
            DuelPoolCount count = CountOf(20, (7, 2), (0, 3));

            Assert.Equal(Option.Some(Part(1)), count.FirstWithSlotLeft(Part(7)));
            Assert.Equal(Option.Some(Part(5)), count.FirstWithSlotLeft(Part(5)));
        }

        [Fact]
        public void A_count_whose_parts_handed_out_every_slot_made_has_none_left()
        {
            DuelPoolCount spent = CountOf(20, (0, 3), (1, 3), (2, 3), (3, 3), (4, 2), (5, 2), (6, 2), (7, 2));
            DuelPoolCount empty = CountOf(0);

            Assert.Equal(0, spent.Left);
            Assert.Equal(0, empty.Left);
            Assert.All(PartNumber.All, part => Assert.Equal(Option.None<PartNumber>(), spent.FirstWithSlotLeft(part)));
            Assert.All(PartNumber.All, part => Assert.Equal(Option.None<PartNumber>(), empty.FirstWithSlotLeft(part)));
        }

        [Fact]
        public void The_count_knows_which_slots_its_parts_handed_out()
        {
            DuelPoolCount count = CountOf(20, (2, 1));

            Assert.True(count.HasHandedOut(new DuelSlot(2)));
            Assert.False(count.HasHandedOut(new DuelSlot(10)));
            Assert.False(count.HasHandedOut(new DuelSlot(3)));
        }

        [Fact]
        public void A_count_whose_part_handed_out_a_slot_never_made_does_not_read()
        {
            Assert.Equal(Option.Some(Part(5)), CountOf(20, (4, 2)).FirstWithSlotLeft(Part(4)));
            Assert.Throws<FormatException>(() => CountOf(20, (4, 3)));
            Assert.Throws<FormatException>(() => CountOf(0, (0, 1)));
        }

        [Fact]
        public void A_count_not_kept_in_eight_parts_is_refused() =>
            Assert.Throws<ArgumentException>(() => new DuelPoolCount(
                PartNumber.All.Skip(1).Select(_ => new Stored<DuelPoolPart>(DuelPoolPart.Zero, "1")).ToList(), new DuelPoolMade(20)));

        /// <summary>A count of the slots made whose parts have handed out the given numbers of slots, and the others none.</summary>
        private static DuelPoolCount CountOf(int made, params (int Part, int Taken)[] taken) =>
            new(
                PartNumber.All
                    .Select(part => new Stored<DuelPoolPart>(new DuelPoolPart(taken.Where(entry => entry.Part == part.Value).Sum(entry => entry.Taken)), "1"))
                    .ToList(),
                new DuelPoolMade(made));

        private static string Field(JObject good) => good.Properties().Select(property => property.Name).Single(name => name != "v");

        private static JObject With(JObject good, string field, JToken value)
        {
            var changed = (JObject)good.DeepClone();
            changed[field] = value;
            return changed;
        }

        private static JObject Without(JObject good, string field)
        {
            var changed = (JObject)good.DeepClone();
            changed.Remove(field);
            return changed;
        }

        private static PartNumber Part(int value) => PartNumber.Of(value);
    }
}
