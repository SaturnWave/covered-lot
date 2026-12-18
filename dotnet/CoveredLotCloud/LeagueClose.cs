using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// The close of a league group once its period is final (docs/league-server.md section 3): each member's final points
    /// from their own daily record, the places they give (Q187), and each member's result written into their record in
    /// place of the group, not yet shown; then the group's item is deleted, so that no entry outlives the close. The first
    /// member back after the period closes their group, and the hourly cleanup closes the groups no member came back to
    /// (<see cref="LeagueCleanup"/>).
    /// A member counts when their record lists the group or holds the period's result. A key whose player deleted their
    /// data does not, nor a player who left the league in the period, whose key is gone. A close can run again, or two at
    /// once: the points are final, a record that holds the period's result keeps it, and a group whose item is gone has
    /// closed. A member who deletes their data between two closes of one group can move the later close's places by one;
    /// the results written before stay.
    /// </summary>
    public sealed class LeagueClose
    {
        /// <summary>How many members' records a close reads, and then writes, at once.</summary>
        public const int CallsAtOnce = 10;

        private readonly ILeagueStore _store;

        public LeagueClose(ILeagueStore store) => _store = store;

        /// <summary>Closes the group of a final period; nothing to do when its item is gone.</summary>
        public async Task CloseAsync(LeagueGroup group)
        {
            IReadOnlyList<LeagueMember> members = await _store.MembersAsync(group);
            if (members.Count == 0)
            {
                return;
            }

            IReadOnlyList<LeaguePlayer> read = await InBatchesAsync(members, member => _store.PlayerAsync(member.Key));
            List<Standing> standings = members
                .Select((member, index) => new Standing(member.Key, read[index]))
                .Where(standing => CountsIn(standing.Read.Record.Value, group))
                .ToList();
            IReadOnlyList<LeaguePoints> points = standings.Select(standing => standing.Read.Daily.PointsIn(group.Period)).ToList();
            IReadOnlyList<LeaguePlace> places = LeagueRules.PlacesOf(points);
            List<Closing> closings = standings
                .Select((standing, index) => new Closing(
                    standing,
                    new LeagueResult(group.Period.Kind, group.Period.Key, places[index], standings.Count, points[index], LeagueRules.BandOf(places[index]))))
                .ToList();
            await InBatchesAsync(closings, closing => KeepResultAsync(closing, group));
            await _store.DeleteGroupAsync(group);
        }

        /// <summary>Whether the record's player counts in the group's close: their record lists the group, or holds the result an earlier close of it wrote.</summary>
        private static bool CountsIn(LeagueRecord record, LeagueGroup group) =>
            record.Groups.Contains(group) || record.ResultIn(group.Period).HasValue;

        /// <summary>
        /// Writes the result into the member's record in place of the group, under the record's write lock, reading the record
        /// again after each write another call made first. Nothing to do once the record no longer lists the group: an earlier
        /// close wrote the result, or the player deleted their data.
        /// </summary>
        private async Task KeepResultAsync(Closing closing, LeagueGroup group)
        {
            string player = closing.Standing.Player;
            Stored<LeagueRecord> stored = closing.Standing.Read.Record;
            for (int pass = 1; pass <= League.PlayerWriteAttempts; pass++)
            {
                if (pass > 1)
                {
                    stored = (await _store.PlayerAsync(player)).Record;
                }

                if (!stored.Value.Groups.Contains(group) || await _store.TryWritePlayerAsync(player, stored, stored.Value.Closing(group, closing.Result)))
                {
                    return;
                }
            }

            throw new InvalidOperationException("Another call changed a member's league record before every write of their result.");
        }

        /// <summary>The calls for the items, <see cref="CallsAtOnce"/> at a time, with their answers in the items' order.</summary>
        private static async Task<IReadOnlyList<TAnswer>> InBatchesAsync<TItem, TAnswer>(IReadOnlyList<TItem> items, Func<TItem, Task<TAnswer>> call)
        {
            var answers = new List<TAnswer>(items.Count);
            foreach (TItem[] batch in items.Chunk(CallsAtOnce))
            {
                answers.AddRange(await Task.WhenAll(batch.Select(call)));
            }

            return answers;
        }

        /// <summary>The calls for the items, <see cref="CallsAtOnce"/> at a time.</summary>
        private static async Task InBatchesAsync<TItem>(IReadOnlyList<TItem> items, Func<TItem, Task> call)
        {
            foreach (TItem[] batch in items.Chunk(CallsAtOnce))
            {
                await Task.WhenAll(batch.Select(call));
            }
        }

        /// <summary>A member as the close read them: their player id, and their league and daily records.</summary>
        private sealed record Standing(string Player, LeaguePlayer Read);

        /// <summary>A member who counts in the close, with the result it gives them.</summary>
        private sealed record Closing(Standing Standing, LeagueResult Result);
    }
}
