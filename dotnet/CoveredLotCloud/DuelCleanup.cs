using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' cleanup (docs/duel-server.md section 4), which Unity's Scheduler starts as a service call with no
    /// player (<see cref="ScheduledCall"/>). It does what no player's call came to do: it finds the duels whose due key has
    /// passed (<see cref="DuelState.DueKey"/>), the longest due first, and stores each deadline passed (Q193), so that an
    /// attempt not sent counts as a concession and a result nobody took goes void; brings both players' records in line with a
    /// duel that ended or went void; and deletes a duel 30 days after that, with the item of its friend's code.
    /// A duel that old may name a player who deleted their online data and whose record did not list it any more
    /// (<see cref="DuelDeletion"/>): that player has no record, and their opponent's forgets them before the duel goes.
    /// It starts no batch after <see cref="Budget"/>, so that the batch under way ends within Cloud Code's 15 seconds a call;
    /// what is left is still due at the next run. Unity's Triggers deliver an event at least once, and each step can run
    /// again, or twice at once: a duel's state is written under its lock, a record takes a duel's end once, and a delete of
    /// what is gone is done.
    /// Once an hour would do for the duels. It runs at 17, 29, 41 and 53 minutes past, and the league's cleanup at 5, so that
    /// the module is called every 12 minutes: left alone for a quarter of an hour it goes cold, and the next player's call
    /// then waits for its start, 13 seconds on production (docs/duel-server.md section 12).
    /// </summary>
    public sealed class DuelCleanup
    {
        /// <summary>The module function that the schedule's trigger calls.</summary>
        public const string FunctionName = "CleanDuels";

        /// <summary>How long a run starts batches for, so that the batch under way still ends within Cloud Code's 15 seconds.</summary>
        public static readonly TimeSpan Budget = TimeSpan.FromSeconds(8);

        private readonly IDuelStore _store;
        private readonly DuelRecords _records;
        private readonly TimeProvider _clock;

        public DuelCleanup(IDuelStore store, TimeProvider clock)
        {
            _store = store;
            _records = new DuelRecords(store);
            _clock = clock;
        }

        /// <summary>One run: the due duels, page by page, until none is left or the budget is spent.</summary>
        public async Task RunAsync()
        {
            DateTimeOffset start = _clock.GetUtcNow();
            DateTimeOffset now = DuelTimes.Now(_clock);
            var looked = new HashSet<DuelId>();
            IReadOnlyList<FoundDuel> page;
            List<FoundDuel> fresh;
            do
            {
                page = await _store.DueAsync(now);

                // The index lags behind the writes, so a page can still show a duel that this run has just stored or deleted.
                fresh = page.Where(found => looked.Add(found.Duel)).ToList();
                foreach (FoundDuel[] batch in fresh.Chunk(CallBatches.CallsAtOnce))
                {
                    if (_clock.GetUtcNow() - start >= Budget)
                    {
                        return;
                    }

                    await CleanAsync(batch, now);
                }
            }
            while (page.Count == DuelItems.MostFound && fresh.Count > 0);
        }

        /// <summary>The batch's duels stored as they are at the moment, then both players' records of those that ended or went void, then the old ones deleted.</summary>
        private async Task CleanAsync(IReadOnlyList<FoundDuel> batch, DateTimeOffset now)
        {
            IReadOnlyList<Option<DuelAt>> stored = await CallBatches.RunAsync(batch, found => StoreAsync(found, now));
            List<DuelAt> closed = stored
                .SelectMany(duel => duel.TryGet(out DuelAt? at) && at.State.Progress.ClosedAt.HasValue ? new[] { at } : Array.Empty<DuelAt>())
                .ToList();
            IReadOnlyDictionary<string, RecordChange> followed = await FollowAsync(closed);
            await CallBatches.RunAsync(closed.Where(duel => IsOld(duel.State, now)).ToList(), duel => DeleteAsync(duel, followed));
        }

        /// <summary>
        /// The duel at the moment, stored so under the lock the search gave, unless it is old and about to be deleted. None when
        /// another call changed it first: the next run finds it again when it is still due.
        /// </summary>
        private async Task<Option<DuelAt>> StoreAsync(FoundDuel found, DateTimeOffset now)
        {
            DuelState state = found.State.Value.ReadAt(now);
            return IsOld(state, now) || (await _store.TryWriteDuelAsync(found.Duel, found.State, state, Option.None<SentRecord>())).HasValue
                ? Option.Some(new DuelAt(found.Duel, state))
                : Option.None<DuelAt>();
        }

        /// <summary>The record of each player the duels name brought in line with them, one write for each player; what came of each.</summary>
        private async Task<IReadOnlyDictionary<string, RecordChange>> FollowAsync(IReadOnlyList<DuelAt> closed)
        {
            List<IGrouping<string, DuelAt>> players = closed
                .SelectMany(duel => duel.State.Players.Select(player => (Id: player.Player, Duel: duel)))
                .GroupBy(pair => pair.Id, pair => pair.Duel, StringComparer.Ordinal)
                .ToList();
            IReadOnlyList<RecordChange> followed = await CallBatches.RunAsync(
                players, player => _records.FollowAsync(player.Key, player.ToList(), seen: false));
            return players.Zip(followed).ToDictionary(pair => pair.First.Key, pair => pair.Second, StringComparer.Ordinal);
        }

        /// <summary>
        /// The old duel deleted, after its friend's code, once no record needs it any more. When other calls kept changing a
        /// record that does, the duel stays, and is still due in the next run.
        /// </summary>
        private async Task DeleteAsync(DuelAt old, IReadOnlyDictionary<string, RecordChange> followed)
        {
            foreach (DuelOpponent player in old.State.Players)
            {
                if (!await IsDoneAsync(old.State, player.Player, followed[player.Player]))
                {
                    return;
                }
            }

            if (old.State.Code.TryGet(out FriendCode? code))
            {
                await _store.DeleteCodeAsync(code);
            }

            await _store.DeleteDuelAsync(old.Duel);
        }

        /// <summary>
        /// Whether the player's record follows the old duel; or, for a player who has no record, since they deleted their online
        /// data, whether their opponent's has forgotten them.
        /// </summary>
        private async Task<bool> IsDoneAsync(DuelState old, string player, RecordChange followed) =>
            followed.Record.WriteLock is not null
                ? followed.IsStored
                : !old.OpponentOf(player).TryGet(out DuelOpponent? opponent)
                    || (await _records.ForgetAsync(opponent.Player, Array.Empty<DuelAt>(), player)).IsStored;

        /// <summary>Whether the duel has been kept its 30 days since it ended or went void.</summary>
        private static bool IsOld(DuelState state, DateTimeOffset now) => state.Progress.KeptUntil.TryGet(out DateTimeOffset until) && until <= now;
    }
}
