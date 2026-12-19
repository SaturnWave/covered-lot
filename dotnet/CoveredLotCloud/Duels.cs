using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The rated duels' server side for one player's call (docs/duel-server.md). StartDuel resumes the player's open attempt,
    /// or takes the oldest waiting result that fits them (Q191), or opens a new duel with a board from the pool, which they
    /// play first. SubmitDuel judges the record of the open attempt and counts it: the first result then waits, hidden, and
    /// the second ends the duel (Q192), which changes both ratings (Q194). GetDuels answers the player's rating, open
    /// attempt, waiting results and last results; GetDuel a closed duel's replays; BlockOpponent keeps a result's opponent
    /// from ever being paired with the player again. Every moment is the server's, to the whole second.
    /// A duel's item is the truth; each player's record follows it. StartDuel and GetDuels read the duels the record lists
    /// first, store each deadline passed (Q193), and bring the record in line, so that a duel's end changes a record once,
    /// whoever's call stores it. A write that fails between the duel's and a record's is mended so at that player's next
    /// call. A player's first StartDuel writes their record before anything else, since Cloud Save's first write of an item
    /// can carry no lock: every write that opens an attempt then carries one. A failed call is no answer; the phone asks
    /// again.
    /// </summary>
    public sealed class Duels
    {
        /// <summary>How many times a call writes a player's record when other calls keep changing it between read and write.</summary>
        public const int RecordWriteAttempts = 3;

        /// <summary>How many times a call writes a duel when other calls keep changing it between read and write.</summary>
        public const int DuelWriteAttempts = 3;

        /// <summary>The most fitting waiting results one StartDuel tries to take before it opens a new duel.</summary>
        public const int MostTries = 5;

        /// <summary>How many times StartDuel starts over when another call of the same player opened an attempt first.</summary>
        private const int StartRounds = 2;

        private readonly IDuelStore _store;
        private readonly DuelPool _pool;

        /// <summary>The caller's player id, which the endpoint took from their token.</summary>
        private readonly string _player;

        private readonly TimeProvider _clock;
        private readonly LeagueNames _names;
        private readonly Func<DuelId> _newId;

        public Duels(IDuelStore store, DuelPool pool, string player, TimeProvider clock, LeagueNames names, Func<DuelId> newId)
        {
            _store = store;
            _pool = pool;
            _player = player;
            _clock = clock;
            _names = names;
            _newId = newId;
        }

        /// <summary>
        /// StartDuel: the player's open attempt, resumed; or else the oldest waiting result that fits them, taken; or else,
        /// with fewer than 3 of their own results waiting, a new duel with a board from the pool (Q191, Q193). A result fits
        /// when it is rated, not the player's own, its first player and they have not blocked one another and were not paired
        /// in the last 24 hours, and its first player's rating lies within the window for the time it has waited.
        /// </summary>
        public async Task<StartDuelAnswer> StartAsync()
        {
            DateTimeOffset now = DuelTimes.Now(_clock);
            for (int round = 1; round <= StartRounds; round++)
            {
                Settled settled = await SettleAsync(now, Purpose.Start);
                DuelRecord record = settled.Record.Value;
                if (record.Open.TryGet(out OpenAttempt? open))
                {
                    StoredDuel duel = settled.Duels[open.Duel];
                    return StartDuelAnswer.Playing(open.Duel, open.Seat, duel.Board, DueOf(duel.State.Value));
                }

                var me = new DuelSide(_player, await NameAsync(), RatingAt(record, now));
                Tried tried = await TakeWaitingAsync(settled, me, now);
                if (tried is Tried.Nothing)
                {
                    tried = record.Waiting.Count >= DuelRules.MostWaiting
                        ? new Tried.Answered(StartDuelAnswer.Full())
                        : await OpenNewAsync(settled.Record, me, now);
                }

                if (tried is Tried.Answered answered)
                {
                    return answered.Answer;
                }
            }

            throw new InvalidOperationException("Another call of the player opened an attempt first in every round.");
        }

        /// <summary>
        /// SubmitDuel: judges the record of the player's open attempt and counts it. The checks run in
        /// <see cref="DuelRefusal"/>'s order, and a refused record changes nothing. The first player's result then waits; the
        /// second's ends the duel, and the answer shows its result with the first player's replay.
        /// </summary>
        public async Task<SubmitDuelAnswer> SubmitAsync(string recordJson)
        {
            DateTimeOffset now = DuelTimes.Now(_clock);
            DuelClaim.OnDuel claim;
            switch (DuelClaim.Of(recordJson))
            {
                case DuelClaim.Refused refused:
                    return SubmitDuelAnswer.Refused(refused.Reason);
                case DuelClaim.OnDuel onDuel:
                    claim = onDuel;
                    break;
                case var other:
                    throw new InvalidOperationException("Not a claim of a duel's record: " + other + ".");
            }

            Option<DailyResult> judged = Option.None<DailyResult>();
            for (int attempt = 1; attempt <= DuelWriteAttempts; attempt++)
            {
                if (!(await _store.DuelAsync(claim.Duel)).TryGet(out StoredDuel? read))
                {
                    return SubmitDuelAnswer.Refused(DuelRefusal.UnknownDuel);
                }

                DuelState state = read.State.Value.ReadAt(now);
                if ((await RefusalOfAsync(claim, read, state)).TryGet(out DuelRefusal reason))
                {
                    return SubmitDuelAnswer.Refused(reason);
                }

                if (!judged.HasValue)
                {
                    switch (AttemptJudgement.Of(recordJson, claim.Record.Level, read.Board))
                    {
                        case AttemptJudgement.Refused refused:
                            return SubmitDuelAnswer.Refused(RefusalOf(refused.Fault));
                        case AttemptJudgement.Finished finished:
                            judged = Option.Some(finished.Result);
                            break;
                        case var other:
                            throw new InvalidOperationException("Not a judgement of a replay: " + other + ".");
                    }
                }

                DuelSeat seat = SeatIn(state);
                if (!judged.TryGet(out DailyResult? result) || !state.SentBy(seat, result, now).TryGet(out DuelState? sent))
                {
                    return SubmitDuelAnswer.Refused(DuelRefusal.TooLate);
                }

                if ((await _store.TryWriteDuelAsync(claim.Duel, read.State, sent, Option.Some(new SentRecord(seat, recordJson)))).TryGet(out Stored<DuelState>? written))
                {
                    return await AnswerSentAsync(read with { State = written }, seat);
                }
            }

            throw new InvalidOperationException("Other calls changed the duel before every write of the attempt.");
        }

        /// <summary>
        /// GetDuels: the player's record brought in line with their duels and answered, every result not shown before marked
        /// new, and then marked seen. The rating shows a "?" while its deviation, grown with the time since its last change,
        /// is high (Q194).
        /// </summary>
        public async Task<GetDuelsAnswer> GetAsync()
        {
            DateTimeOffset now = DuelTimes.Now(_clock);
            Settled settled = await SettleAsync(now, Purpose.Answer);
            DuelRecord shown = settled.Shown;
            DuelAttemptAnswer? open = shown.Open.TryGet(out OpenAttempt? attempt)
                ? DuelAttemptAnswer.Of(attempt.Duel, attempt.Seat, settled.Duels[attempt.Duel].Board, DueOf(settled.Duels[attempt.Duel].State.Value))
                : null;
            return new GetDuelsAnswer(
                DuelRatings.Shown(shown.Rating.Value),
                DuelRatings.IsProvisional(DuelRatings.DeviationAt(shown.Rating, shown.Changed, now)),
                open,
                shown.Waiting.Select(duel => DuelWaitingAnswer.Of(duel, settled.Duels[duel].State.Value)).ToList(),
                shown.Results.Select(DuelResultAnswer.Of).ToList());
        }

        /// <summary>
        /// GetDuel: the records a closed duel of the player's kept, as its text gives the duel's id: the player's own, and the
        /// opponent's once the duel ended (docs/duel-server.md section 8), each when that seat sent one. Unknown for any other
        /// text or duel.
        /// </summary>
        public async Task<GetDuelAnswer> ReplaysAsync(string duel)
        {
            DateTimeOffset now = DuelTimes.Now(_clock);
            if (!DuelId.Parse(duel).TryGet(out DuelId? id) || !(await _store.DuelAsync(id)).TryGet(out StoredDuel? read))
            {
                return GetDuelAnswer.Unknown();
            }

            DuelState state = read.State.Value.ReadAt(now);
            if (!state.SeatOf(_player).TryGet(out DuelSeat seat) || !state.Progress.ClosedAt.HasValue)
            {
                return GetDuelAnswer.Unknown();
            }

            Option<string> theirs = state.Progress is DuelProgress.Ended ? read.RecordOf(OtherSeat(seat)) : Option.None<string>();
            return GetDuelAnswer.Replays(read.RecordOf(seat), theirs);
        }

        /// <summary>
        /// BlockOpponent: the opponent of the player's result of the duel, as its text gives the duel's id, blocked, so that
        /// the two are never paired again either way (docs/duel-server.md section 8). Unknown when no result of the player's
        /// is of that duel with an opponent.
        /// </summary>
        public async Task<BlockOpponentAnswer> BlockAsync(string duel)
        {
            if (!DuelId.Parse(duel).TryGet(out DuelId? id))
            {
                return BlockOpponentAnswer.Unknown();
            }

            for (int pass = 1; pass <= RecordWriteAttempts; pass++)
            {
                Stored<DuelRecord> read = await _store.RecordAsync(_player);
                KeptDuel? kept = read.Value.Results.FirstOrDefault(result => result.Duel.Equals(id));
                if (kept is null || !kept.Opponent.TryGet(out DuelOpponent? opponent))
                {
                    return BlockOpponentAnswer.Unknown();
                }

                if (read.Value.HasBlocked(opponent.Player) || (await _store.TryWriteRecordAsync(_player, read, read.Value.Blocking(opponent.Player))).HasValue)
                {
                    return BlockOpponentAnswer.Blocked();
                }
            }

            throw new InvalidOperationException("Other calls changed the player's duel record before every write of the block.");
        }

        /// <summary>
        /// The player's record brought in line with every duel it lists, each read and its passed deadlines stored first;
        /// written as the purpose asks, unless nothing changed. Shown is the record before any result was marked seen. A duel
        /// whose item is gone, or that does not name the player, is no longer theirs and leaves the record.
        /// </summary>
        private async Task<Settled> SettleAsync(DateTimeOffset now, Purpose purpose)
        {
            for (int pass = 1; pass <= RecordWriteAttempts; pass++)
            {
                Stored<DuelRecord> read = await _store.RecordAsync(_player);
                var duels = new Dictionary<DuelId, StoredDuel>();
                DuelRecord settled = read.Value;
                foreach (DuelId duel in read.Value.Unsettled)
                {
                    if ((await StoredAtAsync(duel, now)).TryGet(out StoredDuel? stored) && stored.State.Value.SeatOf(_player).TryGet(out DuelSeat seat))
                    {
                        duels[duel] = stored;
                        settled = settled.Settling(duel, stored.State.Value, seat, seen: false);
                    }
                    else
                    {
                        settled = settled.Dropping(duel);
                    }
                }

                DuelRecord marked = purpose == Purpose.Answer ? settled.WithEveryResultSeen() : settled;
                bool created = purpose != Purpose.Start || read.WriteLock is not null;
                if (created && JToken.DeepEquals(marked.ToJson(), read.Value.ToJson()))
                {
                    return new Settled(read, settled, duels);
                }

                if ((await _store.TryWriteRecordAsync(_player, read, marked)).TryGet(out Stored<DuelRecord>? written))
                {
                    return new Settled(written, settled, duels);
                }
            }

            throw new InvalidOperationException("Other calls changed the player's duel record before every write of its duels.");
        }

        /// <summary>
        /// The duel's item, with every deadline passed by the moment stored in its state, so that only a stored end changes
        /// a record; None when the item is gone.
        /// </summary>
        private async Task<Option<StoredDuel>> StoredAtAsync(DuelId duel, DateTimeOffset now)
        {
            for (int attempt = 1; attempt <= DuelWriteAttempts; attempt++)
            {
                if (!(await _store.DuelAsync(duel)).TryGet(out StoredDuel? read))
                {
                    return Option.None<StoredDuel>();
                }

                DuelState settled = read.State.Value.ReadAt(now);
                if (settled.Progress.Stage == read.State.Value.Progress.Stage)
                {
                    return Option.Some(read);
                }

                if ((await _store.TryWriteDuelAsync(duel, read.State, settled, Option.None<SentRecord>())).TryGet(out Stored<DuelState>? written))
                {
                    return Option.Some(read with { State = written });
                }
            }

            throw new InvalidOperationException("Other calls changed the duel before every write of its deadlines.");
        }

        /// <summary>
        /// The oldest waiting result that fits the player, claimed: the duel written taken under the lock the search read,
        /// so that two players never take one result. A claim another call beat, or a first player who blocked the player,
        /// which their record holds, moves on to the next result, up to <see cref="MostTries"/> results tried.
        /// </summary>
        private async Task<Tried> TakeWaitingAsync(Settled settled, DuelSide me, DateTimeOffset now)
        {
            DuelRecord record = settled.Record.Value;
            var paired = new HashSet<string>(record.OpponentsSince(now - DuelDeadlines.SamePairGap), StringComparer.Ordinal);
            foreach (StoredDuel own in settled.Duels.Values)
            {
                if (own.State.Value.Second.TryGet(out DuelSide? taker))
                {
                    paired.Add(taker.Player);
                }
            }

            int tries = 0;
            foreach (WaitingDuel candidate in await _store.WaitingSinceAsync(now - DuelDeadlines.WaitTime))
            {
                DuelState waiting = candidate.State.Value;
                if (!Fits(waiting, me, record, paired, now))
                {
                    continue;
                }

                if (tries == MostTries)
                {
                    break;
                }

                tries++;
                if ((await _store.RecordAsync(waiting.First.Player)).Value.HasBlocked(_player)
                    || !waiting.TakenBy(me, now).TryGet(out DuelState? taken)
                    || !(await _store.TryWriteDuelAsync(candidate.Duel, candidate.State, taken, Option.None<SentRecord>())).TryGet(out Stored<DuelState>? claimed))
                {
                    continue;
                }

                StoredDuel read = (await _store.DuelAsync(candidate.Duel)).TryGet(out StoredDuel? item)
                    ? item
                    : throw new InvalidOperationException("A duel this call had just taken has no item.");
                return await KeepAsync(settled.Record, new OpenAttempt(candidate.Duel, DuelSeat.Second), read with { State = claimed }, waiting);
            }

            return new Tried.Nothing();
        }

        /// <summary>Whether the waiting result fits the player (<see cref="StartAsync"/>), all but the first player's own blocks, which their record holds.</summary>
        private bool Fits(DuelState waiting, DuelSide me, DuelRecord record, IReadOnlySet<string> paired, DateTimeOffset now) =>
            waiting.Progress is DuelProgress.Waiting stage
            && stage.Kind == DuelKind.Rated
            && !string.Equals(waiting.First.Player, _player, StringComparison.Ordinal)
            && !record.HasBlocked(waiting.First.Player)
            && !paired.Contains(waiting.First.Player)
            && DuelPairing.InWindow(waiting.First.Rating.Value, me.Rating.Value, now - stage.Since);

        /// <summary>A new rated duel with a board from the pool, the player its first player; or no board, when the pool has none left.</summary>
        private async Task<Tried> OpenNewAsync(Stored<DuelRecord> record, DuelSide me, DateTimeOffset now)
        {
            if (!(await _pool.TakeAsync()).TryGet(out TakenBoard? taken))
            {
                return new Tried.Answered(StartDuelAnswer.NoBoard());
            }

            DuelId duel = _newId();
            Stored<DuelState> created = await _store.CreateDuelAsync(duel, DuelState.Opened(DuelKind.Rated, me, now), taken.Board);
            var stored = new StoredDuel(duel, created, taken.Board, Option.None<string>(), Option.None<string>());
            return await KeepAsync(record, new OpenAttempt(duel, DuelSeat.First), stored, created.Value.WithdrawnAt(now));
        }

        /// <summary>
        /// The attempt written into the player's record as their open one, and answered. When another call of the player
        /// opened an attempt first, the duel goes back as it was before this call (<paramref name="undone"/>): a claimed result
        /// waits again, and a new duel is withdrawn, as nobody will play it.
        /// </summary>
        private async Task<Tried> KeepAsync(Stored<DuelRecord> read, OpenAttempt attempt, StoredDuel duel, DuelState undone)
        {
            Stored<DuelRecord> record = read;
            for (int pass = 1; pass <= RecordWriteAttempts; pass++)
            {
                if (pass > 1)
                {
                    record = await _store.RecordAsync(_player);
                }

                if (record.Value.Open.HasValue)
                {
                    await UndoAsync(duel, undone);
                    return new Tried.Overtaken();
                }

                if ((await _store.TryWriteRecordAsync(_player, record, record.Value.Opening(attempt))).HasValue)
                {
                    return new Tried.Answered(StartDuelAnswer.Playing(attempt.Duel, attempt.Seat, duel.Board, DueOf(duel.State.Value)));
                }
            }

            await UndoAsync(duel, undone);
            throw new InvalidOperationException("Other calls changed the player's duel record before every write of the attempt.");
        }

        /// <summary>The duel put back as it was before this call, under the lock this call's own write gave it.</summary>
        private async Task UndoAsync(StoredDuel duel, DuelState undone)
        {
            if (!(await _store.TryWriteDuelAsync(duel.Duel, duel.State, undone, Option.None<SentRecord>())).HasValue)
            {
                throw new InvalidOperationException("Another call changed a duel that this call had just written, before this call put it back.");
            }
        }

        /// <summary>
        /// The refusal the duel gives the record before its replay, in <see cref="DuelRefusal"/>'s order: not one of the
        /// player's duels (unknown duel); another board than the duel's (unknown board); their attempt sent already, or not
        /// sent in its time (too late). None when the record goes on to its replay, which needs the attempt to be the one the
        /// player's record holds open: a duel whose attempt is open with the player's record not holding it, as a call that
        /// failed between the two writes leaves it, is no duel of theirs (unknown duel).
        /// </summary>
        private async Task<Option<DuelRefusal>> RefusalOfAsync(DuelClaim.OnDuel claim, StoredDuel read, DuelState state)
        {
            if (!state.SeatOf(_player).TryGet(out DuelSeat seat))
            {
                return Option.Some(DuelRefusal.UnknownDuel);
            }

            if (read.Board.Fingerprint.Hex != claim.Record.Level.Fingerprint.Hex)
            {
                return Option.Some(DuelRefusal.UnknownBoard);
            }

            if (state.PlayOf(seat).TryGet(out DuelPlay? played))
            {
                return Option.Some(played is DuelPlay.Counted ? DuelRefusal.AlreadySent : DuelRefusal.TooLate);
            }

            bool isOpenHere = (await _store.RecordAsync(_player)).Value.Open.TryGet(out OpenAttempt? open) && open.Duel.Equals(claim.Duel) && open.Seat == seat;
            return isOpenHere ? Option.None<DuelRefusal>() : Option.Some(DuelRefusal.UnknownDuel);
        }

        /// <summary>
        /// The answer to a counted attempt, the duel's write done. The player's record follows the duel: the first result
        /// moves to the waiting results; the second ends the duel in both players' records, the player's marked seen, since
        /// the answer shows it. A record whose writes all fail follows at its player's next call.
        /// </summary>
        private async Task<SubmitDuelAnswer> AnswerSentAsync(StoredDuel duel, DuelSeat seat)
        {
            DuelState state = duel.State.Value;
            DuelRecord mine = await FollowAsync(_player, duel.Duel, state, seat, seen: seat == DuelSeat.Second);
            if (seat == DuelSeat.First)
            {
                return SubmitDuelAnswer.Waited(DuelWaitingAnswer.Of(duel.Duel, state));
            }

            await FollowAsync(state.First.Player, duel.Duel, state, DuelSeat.First, seen: false);
            KeptDuel result = mine.Results.FirstOrDefault(kept => kept.Duel.Equals(duel.Duel))
                ?? throw new InvalidOperationException("The player's record did not list the duel whose attempt they sent.");
            return SubmitDuelAnswer.Ended(DuelResultAnswer.Of(result), duel.FirstRecord);
        }

        /// <summary>
        /// The player's record brought in line with the duel, written unless nothing changed; the record as this call left it,
        /// written or not, when other calls changed it before every write.
        /// </summary>
        private async Task<DuelRecord> FollowAsync(string player, DuelId duel, DuelState state, DuelSeat seat, bool seen)
        {
            DuelRecord followed = DuelRecord.New;
            for (int pass = 1; pass <= RecordWriteAttempts; pass++)
            {
                Stored<DuelRecord> read = await _store.RecordAsync(player);
                followed = read.Value.Settling(duel, state, seat, seen);
                if (ReferenceEquals(followed, read.Value) || (await _store.TryWriteRecordAsync(player, read, followed)).HasValue)
                {
                    return followed;
                }
            }

            return followed;
        }

        /// <summary>The name the player's league record holds, drawn and kept there first when it holds none (docs/duel-server.md section 8).</summary>
        private async Task<LeagueName> NameAsync()
        {
            for (int pass = 1; pass <= RecordWriteAttempts; pass++)
            {
                Stored<LeagueRecord> read = await _store.LeagueRecordAsync(_player);
                if (read.Value.Name.TryGet(out LeagueName name))
                {
                    return name;
                }

                LeagueName drawn = _names.Draw();
                if (await _store.TryWriteLeagueRecordAsync(_player, read, read.Value.Named(drawn)))
                {
                    return drawn;
                }
            }

            throw new InvalidOperationException("Other calls changed the player's league record before every write of their name.");
        }

        /// <summary>The player's rating at the moment, its deviation grown with the time since its last change, as a new attempt keeps it.</summary>
        private static DuelRating RatingAt(DuelRecord record, DateTimeOffset now) =>
            record.Rating with { Deviation = DuelRatings.DeviationAt(record.Rating, record.Changed, now) };

        private DuelSeat SeatIn(DuelState state) =>
            state.SeatOf(_player).TryGet(out DuelSeat seat) ? seat : throw new InvalidOperationException("The player is not one of the duel's players.");

        private static DateTimeOffset DueOf(DuelState state) =>
            state.Progress.Due.TryGet(out DateTimeOffset due) ? due : throw new InvalidOperationException("An open attempt's duel has a deadline.");

        private static DuelSeat OtherSeat(DuelSeat seat) => seat == DuelSeat.First ? DuelSeat.Second : DuelSeat.First;

        /// <summary>The duels' refusal for the replay's fault.</summary>
        private static DuelRefusal RefusalOf(AttemptFault fault) => fault switch
        {
            AttemptFault.InvalidReplay => DuelRefusal.InvalidReplay,
            AttemptFault.NotFinished => DuelRefusal.NotFinished,
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "Not a fault of a replay."),
        };

        /// <summary>What a call brings the player's record in line for. Closed set.</summary>
        private enum Purpose
        {
            /// <summary>StartDuel's: a record the player does not have yet is written, so that the write that opens an attempt carries a lock.</summary>
            Start,

            /// <summary>GetDuels': every result is marked seen, since the answer shows them all.</summary>
            Answer,
        }

        /// <summary>The player's record as a call left it, written or read; the record before any result was marked seen; and the duels it listed, as read and stored.</summary>
        private sealed record Settled(Stored<DuelRecord> Record, DuelRecord Shown, IReadOnlyDictionary<DuelId, StoredDuel> Duels);

        /// <summary>What a try to start a duel came to. Closed set: an answer; nothing to take; or another call of the player opened an attempt first.</summary>
        private abstract record Tried
        {
            private Tried()
            {
            }

            public sealed record Answered(StartDuelAnswer Answer) : Tried;

            public sealed record Nothing : Tried;

            public sealed record Overtaken : Tried;
        }
    }
}
