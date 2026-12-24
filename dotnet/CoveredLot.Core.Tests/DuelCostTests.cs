using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Tests.Support;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What one rated duel costs in Cloud Save, between two players who have duelled before: the counts the duels' note
    /// reckons its cost with (docs/duel-server.md section 11). Unity bills each of these calls, so a change that adds one to
    /// a duel shows here.
    /// </summary>
    public sealed class DuelCostTests : DuelServerTests
    {
        /// <summary>How long the first player's result waits for the second, whose rating their first duel left 483 points lower.</summary>
        private static readonly TimeSpan Wait = 3 * Hour;

        [Fact]
        public async Task The_first_player_s_side_of_a_duel_takes_eight_reads_a_search_six_writes_and_a_delete()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            _ = await GetAsync(One, Noon + 3 * Hour);
            DateTimeOffset opened = Noon + 2 * Day;

            IReadOnlyList<string> start = await CallsOfAsync(() => StartAsync(One, opened));
            IReadOnlyList<string> send = await CallsOfAsync(() => SubmitAsync(One, opened, DuelRecordJson(WonAlongTheParPath(), Id(2))));
            _ = await StartAsync(Two, opened + Wait);
            _ = await SubmitAsync(Two, opened + Wait, DuelRecordJson(FailedAlongALosingOrder(), Id(2)));
            IReadOnlyList<string> see = await CallsOfAsync(() => GetAsync(One, opened + Wait + Hour));

            Assert.Equal(
                new[]
                {
                    "read record", "read league", "search waiting", "create duel", "write record",
                    "read count", "write part", "read slot", "delete slot",
                },
                start);
            Assert.Equal(new[] { "read duel", "read record", "write duel", "read record", "write record" }, send);
            Assert.Equal(new[] { "read record", "write record" }, see);
            Assert.Equal((8, 1, 6, 1), CountsOf(start.Concat(send).Concat(see)));
        }

        [Fact]
        public async Task The_second_player_s_side_of_a_duel_takes_nine_reads_a_search_and_five_writes()
        {
            await PlayToAnEndAsync(One, Two, Noon);
            DateTimeOffset opened = Noon + 2 * Day;
            _ = await WaitWithAWinAsync(One, opened, Id(2));

            IReadOnlyList<string> start = await CallsOfAsync(() => StartAsync(Two, opened + Wait));
            IReadOnlyList<string> send = await CallsOfAsync(() => SubmitAsync(Two, opened + Wait, DuelRecordJson(FailedAlongALosingOrder(), Id(2))));
            IReadOnlyList<string> see = await CallsOfAsync(() => GetAsync(Two, opened + Wait + Hour));

            Assert.Equal(new[] { "read record", "read league", "search waiting", "read record", "write duel", "read duel", "write record" }, start);
            Assert.Equal(
                new[] { "read duel", "read record", "write duel", "read record", "write record", "read record", "write record" }, send);
            Assert.Equal(new[] { "read record" }, see);
            Assert.Equal((9, 1, 5, 0), CountsOf(start.Concat(send).Concat(see)));
        }

        [Fact]
        public async Task A_line_takes_three_reads_and_two_writes()
        {
            await PlayToAnEndAsync(One, Two, Noon);

            IReadOnlyList<string> say = await CallsOfAsync(() => SayAsync(One, Noon + Wait, Id(1).Hex, "good-duel"));

            Assert.Equal(new[] { "read record", "read duel", "read record", "write record", "write record" }, say);
        }

        /// <summary>What the module's call did in Cloud Save, then in the pool, in order, without whose item or which slot: "read record".</summary>
        private async Task<IReadOnlyList<string>> CallsOfAsync(Func<Task<string>> call)
        {
            int inCloud = Cloud.Calls.Count;
            int inPool = Pool.Calls.Count;
            _ = await call();
            return Cloud.Calls.Skip(inCloud).Concat(Pool.Calls.Skip(inPool)).Select(KindOf).ToList();
        }

        private static string KindOf(string call) => string.Join(' ', call.Split(' ', '-').Take(2));

        /// <summary>The reads, the searches, the writes, a new duel's batch counted as one, and the deletes.</summary>
        private static (int Reads, int Searches, int Writes, int Deletes) CountsOf(IEnumerable<string> calls)
        {
            ILookup<string, string> kinds = calls.ToLookup(call => call.Split(' ')[0], StringComparer.Ordinal);
            return (kinds["read"].Count(), kinds["search"].Count(), kinds["write"].Count() + kinds["create"].Count(), kinds["delete"].Count());
        }
    }
}
