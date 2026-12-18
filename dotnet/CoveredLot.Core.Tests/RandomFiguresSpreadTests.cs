using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLotCloud;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The module's spread of the figures' writes (Q185): a call's first part is drawn from all eight; after a conflict it
    /// moves to one of the other seven parts, each as likely as another; and its wait is drawn below a bound that doubles
    /// with each conflict, from 25 ms up to 200 ms, so that its waits come to less than 1.375 s over its tries. The shared
    /// spread draws within those bounds.
    /// </summary>
    public sealed class RandomFiguresSpreadTests
    {
        [Fact]
        public void A_call_s_first_part_is_drawn_from_all_eight()
        {
            var bounds = new List<int>();
            var spread = new RandomFiguresSpread(bound =>
            {
                bounds.Add(bound);
                return bound - 1;
            });

            Assert.Equal(FiguresPartNumber.Of(7), spread.FirstPart());
            Assert.Equal(new[] { FiguresPartNumber.Count }, bounds);
        }

        [Fact]
        public void After_a_conflict_a_call_moves_to_one_of_the_seven_other_parts_each_drawn_once()
        {
            foreach (FiguresPartNumber busy in FiguresPartNumber.All)
            {
                var bounds = new List<int>();
                IEnumerable<FiguresPartNumber> reached = Enumerable.Range(0, FiguresPartNumber.Count - 1)
                    .Select(draw => new RandomFiguresSpread(bound =>
                    {
                        bounds.Add(bound);
                        return draw;
                    }).PartAfter(busy))
                    .ToList();

                Assert.Equal(FiguresPartNumber.All.Where(part => part != busy), reached.OrderBy(part => part.Value));
                Assert.All(bounds, bound => Assert.Equal(FiguresPartNumber.Count - 1, bound));
            }
        }

        [Theory]
        [InlineData(1, 25)]
        [InlineData(2, 50)]
        [InlineData(3, 100)]
        [InlineData(4, 200)]
        [InlineData(DailyLot.FiguresWriteAttempts - 1, 200)]
        [InlineData(int.MaxValue, 200)]
        public void The_bound_of_the_wait_doubles_with_each_conflict_up_to_200_ms_and_the_wait_is_drawn_below_it(int conflicts, int bound)
        {
            var bounds = new List<int>();
            var spread = new RandomFiguresSpread(given =>
            {
                bounds.Add(given);
                return given - 1;
            });

            Assert.Equal(bound, RandomFiguresSpread.BoundAfter(conflicts));
            Assert.Equal(TimeSpan.FromMilliseconds(bound - 1), spread.PauseAfter(conflicts));
            Assert.Equal(new[] { bound }, bounds);
        }

        [Fact]
        public void A_wait_follows_a_conflict()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RandomFiguresSpread.BoundAfter(0));
        }

        [Fact]
        public void A_call_s_waits_come_to_less_than_1375_ms_over_its_tries()
        {
            Assert.Equal(1375, Enumerable.Range(1, DailyLot.FiguresWriteAttempts - 1).Sum(RandomFiguresSpread.BoundAfter));
            Assert.Equal(RandomFiguresSpread.LongestBoundMilliseconds, RandomFiguresSpread.BoundAfter(DailyLot.FiguresWriteAttempts - 1));
        }

        [Fact]
        public void The_shared_spread_draws_within_its_bounds()
        {
            RandomFiguresSpread shared = RandomFiguresSpread.Shared;
            for (int draw = 0; draw < 1000; draw++)
            {
                FiguresPartNumber busy = shared.FirstPart();
                int conflicts = (draw % 12) + 1;

                Assert.NotEqual(busy, shared.PartAfter(busy));
                Assert.InRange(shared.PauseAfter(conflicts), TimeSpan.Zero, TimeSpan.FromMilliseconds(RandomFiguresSpread.BoundAfter(conflicts) - 1));
            }
        }
    }
}
