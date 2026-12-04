using System;
using CoveredLot.Core.Data;
using PuzzleCore;
using PuzzleCore.Records;
using SharedClient.Analytics;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The attempts started at each level (P12 item 8): the schema's attempt_index, 1 for a level's first and per level,
    /// kept as text in the ordinal order of the level ids and read back strictly.
    /// </summary>
    public sealed class AttemptCountsTests
    {
        private static readonly LevelId Twelve = Id("greybox-jam-1-a-0012");
        private static readonly LevelId Three = Id("greybox-jam-1-a-0003");

        [Fact]
        public void Attempts_are_counted_from_1_per_level()
        {
            AttemptCounts counts = AttemptCounts.None
                .WithOneMore(Twelve, out AttemptIndex first)
                .WithOneMore(Twelve, out AttemptIndex second)
                .WithOneMore(Three, out AttemptIndex otherFirst);

            Assert.Equal(new[] { 1, 2, 1 }, new[] { first.Value, second.Value, otherFirst.Value });
            Assert.Equal(2, counts.StartedAt(Twelve));
            Assert.Equal(1, counts.StartedAt(Three));
            Assert.Equal(0, counts.StartedAt(Id("greybox-jam-1-b-0012")));
            Assert.Equal(0, AttemptCounts.None.StartedAt(Twelve));
        }

        [Fact]
        public void The_counts_are_written_in_the_order_of_the_ids_and_read_back()
        {
            AttemptCounts counts = AttemptCounts.None.WithOneMore(Twelve, out _).WithOneMore(Twelve, out _).WithOneMore(Three, out _);
            const string text = "covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003 1\ngreybox-jam-1-a-0012 2\n";

            AttemptCounts read = AttemptCounts.Read(text).TryGet(out AttemptCounts? back) ? back : throw new XunitException("Did not read.");

            Assert.Equal(text, counts.ToText());
            Assert.Equal(text, read.ToText());
            Assert.Equal(2, read.StartedAt(Twelve));
            Assert.Equal("covered-lot-greybox-attempts 1\n", AttemptCounts.None.ToText());
            Assert.True(AttemptCounts.Read("covered-lot-greybox-attempts 1\n").HasValue);
        }

        [Theory]
        [InlineData("")]
        [InlineData("covered-lot-greybox-attempts 1")]
        [InlineData("covered-lot-greybox-attempts 2\n")]
        [InlineData("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003 0\n")]
        [InlineData("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003 01\n")]
        [InlineData("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003 -1\n")]
        [InlineData("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003 2147483648\n")]
        [InlineData("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003 1\ngreybox-jam-1-a-0003 2\n")]
        [InlineData("covered-lot-greybox-attempts 1\nGreybox-jam-1-a-0003 1\n")]
        [InlineData("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003  1\n")]
        [InlineData("covered-lot-greybox-attempts 1\n\n")]
        [InlineData("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0012 2\ngreybox-jam-1-a-0003 1\n")]
        [InlineData("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003 1000001\n")]
        public void Anything_else_reads_as_none(string text)
        {
            Assert.False(AttemptCounts.Read(text).HasValue);
        }

        [Fact]
        public void A_levels_count_stops_at_the_most_attempts()
        {
            AttemptCounts most = AttemptCounts.Read("covered-lot-greybox-attempts 1\ngreybox-jam-1-a-0003 1000000\n").TryGet(out AttemptCounts? read) ? read : throw new XunitException("Did not read.");

            AttemptCounts after = most.WithOneMore(Three, out AttemptIndex index);

            Assert.Equal(1_000_000, AttemptCounts.MostAttempts);
            Assert.Equal(AttemptCounts.MostAttempts, index.Value);
            Assert.Equal(AttemptCounts.MostAttempts, after.StartedAt(Three));
            Assert.True(AttemptCounts.Read(after.ToText()).HasValue);
        }

        [Fact]
        public void An_attempt_is_at_a_level_with_an_id()
        {
            Assert.Throws<ArgumentException>(() => AttemptCounts.None.WithOneMore(default, out _));
        }

        private static LevelId Id(string text) => LevelId.Parse(text).TryGet(out LevelId id) ? id : throw new XunitException("no id");
    }
}
