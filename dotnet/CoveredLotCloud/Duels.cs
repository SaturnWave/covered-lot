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
    /// The duels' server side for one player's call (docs/duel-server.md). StartDuel resumes the player's open attempt, or
    /// takes the oldest waiting result that fits them (Q191), or opens a new rated duel with a board from the pool, which they
    /// play first. CreateFriendDuel resumes the open attempt too, or opens a new friend duel the same way, whose code the
    /// answers show once its first result is in, and JoinFriendDuel takes the duel of a friend's code (Q196). SubmitDuel judges
    /// the record of the open attempt and counts it: the first result then waits, hidden, and the second ends the duel (Q192),
    /// which changes both ratings when it is rated (Q194). GetDuels answers the player's rating, open attempt, waiting results
    /// and last results; GetDuel a closed duel's replays; BlockOpponent keeps a result's opponent from ever playing the player
    /// again; SayLine says one ready-made line to a result's opponent (Q232). Every moment is the server's, to the whole second.
    /// A duel's item is the truth; each player's record follows it. The calls that open an attempt and GetDuels read the duels
    /// the record lists first, store each deadline passed (Q193), and bring the record in line, the opponent's first in a duel
    /// that is over, so that a duel's end changes a record once, whoever's call stores it; the cleanup does the same
    /// for players who make no call (<see cref="DuelCleanup"/>). A write that fails between the duel's and a record's is
    /// mended so at that player's next call. A player's first call that opens an attempt writes their record before anything
    /// else, since Cloud Save's first write of an item can carry no lock: every write that opens an attempt then carries one.
    /// A failed call is no answer; the phone asks again.
    /// </summary>
    public sealed class Duels
    {
        /// <summary>How many times a call writes a player's record when other calls keep changing it between read and write.</summary>
        public const int RecordWriteAttempts = 3;

        /// <summary>How many times a call writes a duel when other calls keep changing it between read and write.</summary>
        public const int DuelWriteAttempts = 3;

        /// <summary>The most fitting waiting results one StartDuel tries to take before it opens a new duel.</summary>
        public const int MostTries = 5;

        /// <summary>How many times StartDuel and CreateFriendDuel start over when another call of the same player opened an attempt first.</summary>
        private const int StartRounds = 2;

        /// <summary>How many codes CreateFriendDuel draws to find one that no duel has: with 28^8 codes, the first is free but for a freak chance.</summary>
        private const int CodeDraws = 3;

        private readonly IDuelStore _store;
        private readonly DuelRecords _records;
        private readonly DuelPool _pool;

        /// <summary>The caller's player id, which the endpoint took from their token.</summary>
        private readonly string _player;

        private readonly TimeProvider _clock;
        private readonly PlayerBadges _badges;
        private readonly Func<DuelId> _newId;
        private readonly Func<FriendCode> _newCode;

        public Duels(
            IDuelStore store, DuelPool pool, string player, TimeProvider clock, LeagueNames names, Func<DuelId> newId, Func<FriendCode> newCode)
        {
            _store = store;
            _records = new DuelRecords(store);
            _pool = pool;
            _player = player;
            _clock = clock;
            _badges = new PlayerBadges(store, player, names);
            _newId = newId;
            _newCode = newCode;
        }

        /// <summary>
        /// StartDuel: the player's open attempt, resumed; or else the oldest waiting result that fits them, taken; or else,
        /// with fewer than 3 of their own results waiting, a new duel with a board from the pool (Q191, Q193). A result fits
        /// when it is rated, not the player's own, its first player and they have not blocked one another and were not paired
        /// in the last 24 hours, and its first player's rating lies within the window for the time it has waited.
        /// </summary>
        public Task<StartDuelAnswer> StartAsync() => PlayAsync(DuelKind.Rated);

        /// <summary>
        /// CreateFriendDuel: the player's open attempt, of either kind, resumed; or else, with fewer than 3 of their own results
        /// waiting, a new friend duel with a board from the pool, which they play first (Q196). The duel's code is drawn with it,
        /// and the answers show it once the first result is in, so that no friend plays before it.
        /// </summary>
        public Task<StartDuelAnswer> CreateFriendAsync() => PlayAsync(DuelKind.Friend);

        /// <summary>
        /// JoinFriendDuel: the friend duel the code leads to, taken, which the player then plays second (Q196). The first check
        /// that the code fails, in <see cref="DuelJoinRefusal"/>'s order, refuses it, which leaves the duel as it is. The player's own
        /// open attempt in the duel is resumed, and opened in their record first when the call that took the duel failed before
        /// that write.
        /// </summary>
        public async Task<JoinFriendDuelAnswer> JoinFriendAsync(string code)
        {
            DateTimeOffset now = DuelTimes.Now(_clock);
            if (!FriendCode.Parse(code).TryGet(out FriendCode? typed) || !(await _store.DuelOfCodeAsync(typed)).TryGet(out DuelId? duel))
            {
                return JoinFriendDuelAnswer.Refused(DuelJoinRefusal.UnknownCode);
            }

            for (int round = 1; round <= DuelWriteAttempts; round++)
            {
                Settled settled = await SettleAsync(now, Purpose.Start);
                if (!(await _store.DuelAsync(duel)).TryGet(out StoredDuel? read))
                {
                    return JoinFriendDuelAnswer.Refused(DuelJoinRefusal.UnknownCode);
                }

                DuelState state = read.State.Value.ReadAt(now);
                if ((await JoinRefusalOfAsync(duel, state, settled.Record.Value)).TryGet(out DuelJoinRefusal reason))
                {
                    return JoinFriendDuelAnswer.Refused(reason);
                }

                Option<DuelAttemptAnswer> opened = state.SeatOf(_player).HasValue
                    ? await ResumeFriendAsync(settled.Record, read)
                    : await TakeFriendAsync(settled.Record, read, state, now);
                if (opened.TryGet(out DuelAttemptAnswer? attempt))
                {
                    return JoinFriendDuelAnswer.Playing(attempt);
                }
            }

            throw new InvalidOperationException("Other calls changed the friend duel or the player's duel record before every write of the attempt.");
        }

        /// <summary>The rounds of StartDuel and CreateFriendDuel: only a rated duel's start searches the waiting results.</summary>
        private async Task<StartDuelAnswer> PlayAsync(DuelKind kind)
        {
            DateTimeOffset now = DuelTimes.Now(_clock);
            for (int round = 1; round <= StartRounds; round++)
            {
                Settled settled = await SettleAsync(now, Purpose.Start);
                DuelRecord record = settled.Record.Value;
                if (record.Open.TryGet(out OpenAttempt? open))
                {
                    return StartDuelAnswer.Playing(DuelAttemptAnswer.Of(settled.Duels[open.Duel], open.Seat));
                }

                var me = new DuelSide(_player, await _badges.GetAsync(), RatingAt(record, now));
                Tried tried = kind == DuelKind.Rated ? await TakeWaitingAsync(settled, me, now) : new Tried.Nothing();
                if (tried is Tried.Nothing)
                {
                    tried = record.Waiting.Count >= DuelRules.MostWaiting
                        ? new Tried.Answered(StartDuelAnswer.Full())
                        : await OpenNewAsync(kind, settled.Record, me, now);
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
                ? DuelAttemptAnswer.Of(settled.Duels[attempt.Duel], attempt.Seat)
                : null;
            return new GetDuelsAnswer(
                shown.ShownRating,
                shown.IsProvisionalAt(now),
                open,
                shown.Waiting.Select(duel => DuelWaitingAnswer.Of(duel, settled.Duels[duel].State.Value)).ToList(),
                shown.Results.Select(result => DuelResultAnswer.Of(result, shown)).ToList());
        }

        /// <summary>
        /// GetDuel: the board of a closed duel of the player's, as its text gives the duel's id, and the records the duel kept:
        /// the player's own, and the opponent's once the duel ended (docs/duel-server.md section 8), each when that seat sent
        /// one. Unknown for any other text or duel.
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

            Option<string> theirs = state.Progress is DuelProgress.Ended ? read.RecordOf(DuelState.OtherSeat(seat)) : Option.None<string>();
            return GetDuelAnswer.Replays(read.Board, read.RecordOf(seat), theirs);
        }

        /// <summary>
        /// BlockOpponent: the opponent of the player's result of the duel, as its text gives the duel's id, blocked, so that
        /// the two never play one another again, by the pairing or by a code, either way (docs/duel-server.md section 8). Unknown
        /// when no result of the player's is of that duel with an opponent.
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
                if (!read.Value.ResultIn(id).TryGet(out KeptDuel? kept) || !kept.Opponent.TryGet(out DuelOpponent? opponent))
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
        /// SayLine: the player's line to the opponent of their result of the duel, as the texts give the duel's id and the line's
        /// name (Q232). A player says one line in a duel: the first they said stands, whatever a later call asks, and the answer
        /// names it. The opponent's record has it before the player's own, so that after a call that failed on the way the next
        /// one says the line that has reached them. Unknown for any other text, when no result of the player's is of that duel
        /// with an opponent and a try from both, and when the player has blocked the opponent. An opponent who has blocked the
        /// player does not hear them, which the answer does not tell.
        /// </summary>
        public async Task<SayLineAnswer> SayAsync(string duel, string line)
        {
            if (!DuelId.Parse(duel).TryGet(out DuelId? id) || !DuelAnswerJson.LineNamed(line).TryGet(out DuelLine wished))
            {
                return SayLineAnswer.Unknown();
            }

            for (int pass = 1; pass <= RecordWriteAttempts; pass++)
            {
                Stored<DuelRecord> read = await _store.RecordAsync(_player);
                if (!read.Value.ResultIn(id).TryGet(out KeptDuel? kept)
                    || !kept.Partner.TryGet(out DuelOpponent? opponent)
                    || read.Value.HasBlocked(opponent.Player))
                {
                    return SayLineAnswer.Unknown();
                }

                if (kept.Said.TryGet(out DuelLine said))
                {
                    return SayLineAnswer.Said(said);
                }

                DuelLine standing = await TellAsync(opponent.Player, id, wished);
                if ((await _store.TryWriteRecordAsync(_player, read, read.Value.Saying(id, standing))).HasValue)
                {
                    return SayLineAnswer.Said(standing);
                }
            }

            throw new InvalidOperationException("Other calls changed the player's duel record before every write of the line.");
        }

        /// <summary>The opponent told the player's line after the duel; the line that stands: this one, or the one an earlier call of the player's has told them.</summary>
        private async Task<DuelLine> TellAsync(string opponent, DuelId duel, DuelLine line)
        {
            DuelAt[] ended = (await _store.DuelAsync(duel)).TryGet(out StoredDuel? stored) ? new[] { new DuelAt(duel, stored.State.Value) } : Array.Empty<DuelAt>();
            RecordChange told = await _records.TellAsync(opponent, ended, duel, line, _player);
            if (!told.IsStored)
            {
                throw new InvalidOperationException("Other calls changed the opponent's duel record before every write of the line.");
            }

            return told.Record.Value.ResultIn(duel).TryGet(out KeptDuel? theirs) ? theirs.Heard.Or(line) : line;
        }

        /// <summary>
        /// The player's record brought in line with every duel it lists, each read and its passed deadlines stored first;
        /// written as the purpose asks, unless nothing changed. Shown is the record before any result was marked seen. A duel
        /// whose item is gone, or that does not name the player, is no longer theirs and leaves the record. The opponent's
        /// record follows a duel that is over before the player's does, which lists the duel until then, so that a call that
        /// fails on the way leaves both to the player's next one.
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

                await FollowOpponentsAsync(duels.Values);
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

        /// <summary>The record of the player's opponent brought in line with each of the duels that is over, as the first call to find it so leaves it.</summary>
        private async Task FollowOpponentsAsync(IEnumerable<StoredDuel> duels)
        {
            foreach (StoredDuel duel in duels.Where(duel => duel.State.Value.Progress.ClosedAt.HasValue))
            {
                if (duel.State.Value.OpponentOf(_player).TryGet(out DuelOpponent? opponent))
                {
                    await _records.FollowAsync(opponent.Player, new[] { new DuelAt(duel.Duel, duel.State.Value) }, seen: false);
                }
            }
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
                if (own.State.Value.OpponentOf(_player).TryGet(out DuelOpponent? taker))
                {
                    paired.Add(taker.Player);
                }
            }

            int tries = 0;
            foreach (FoundDuel candidate in await _store.WaitingSinceAsync(now - DuelDeadlines.WaitTime))
            {
                DuelState waiting = candidate.State.Value;
                if (!FirstOfFitting(waiting, me, record, paired, now).TryGet(out DuelOpponent? first))
                {
                    continue;
                }

                if (tries == MostTries)
                {
                    break;
                }

                tries++;
                if ((await _store.RecordAsync(first.Player)).Value.HasBlocked(_player)
                    || !waiting.TakenBy(me, now).TryGet(out DuelState? taken)
                    || !(await _store.TryWriteDuelAsync(candidate.Duel, candidate.State, taken, Option.None<SentRecord>())).TryGet(out Stored<DuelState>? claimed))
                {
                    continue;
                }

                StoredDuel read = (await _store.DuelAsync(candidate.Duel)).TryGet(out StoredDuel? item)
                    ? item
                    : throw new InvalidOperationException("A duel this call had just taken has no item.");
                return TriedBy(await KeepAsync(settled.Record, new OpenAttempt(candidate.Duel, DuelSeat.Second), read with { State = claimed }, waiting));
            }

            return new Tried.Nothing();
        }

        /// <summary>The first player of a waiting result that fits the player (<see cref="StartAsync"/>), all but the first player's own blocks, which their record holds; None when it does not fit.</summary>
        private Option<DuelOpponent> FirstOfFitting(DuelState waiting, DuelSide me, DuelRecord record, IReadOnlySet<string> paired, DateTimeOffset now) =>
            waiting.Progress is DuelProgress.Waiting stage
            && stage.Kind == DuelKind.Rated
            && waiting.First.Who.TryGet(out DuelOpponent? first)
            && !string.Equals(first.Player, _player, StringComparison.Ordinal)
            && !record.HasBlocked(first.Player)
            && !paired.Contains(first.Player)
            && DuelPairing.InWindow(waiting.First.Rating.Value, me.Rating.Value, now - stage.Since)
                ? waiting.First.Who
                : Option.None<DuelOpponent>();

        /// <summary>
        /// A new duel of the kind with a board from the pool, the player its first player; or no board, when the pool has none
        /// left. A friend duel's code leads to it before the player's record lists it, so that a listed duel's code always works.
        /// </summary>
        private async Task<Tried> OpenNewAsync(DuelKind kind, Stored<DuelRecord> record, DuelSide me, DateTimeOffset now)
        {
            if (!(await _pool.TakeAsync()).TryGet(out TakenBoard? taken))
            {
                return new Tried.Answered(StartDuelAnswer.NoBoard());
            }

            DuelId duel = _newId();
            DuelState opened = kind == DuelKind.Friend ? DuelState.OpenedForFriend(await UnusedCodeAsync(), me, now) : DuelState.OpenedRated(me, now);
            Stored<DuelState> created = await _store.CreateDuelAsync(duel, opened, taken.Board);
            if (opened.Code.TryGet(out FriendCode? code))
            {
                await _store.WriteCodeAsync(code, duel);
            }

            var stored = new StoredDuel(duel, created, taken.Board, Option.None<string>(), Option.None<string>());
            return TriedBy(await KeepAsync(record, new OpenAttempt(duel, DuelSeat.First), stored, created.Value.WithdrawnAt(now)));
        }

        /// <summary>A drawn code that leads to no duel.</summary>
        private async Task<FriendCode> UnusedCodeAsync()
        {
            for (int draw = 1; draw <= CodeDraws; draw++)
            {
                FriendCode code = _newCode();
                if (!(await _store.DuelOfCodeAsync(code)).HasValue)
                {
                    return code;
                }
            }

            throw new InvalidOperationException("Every friend duel's code drawn was another duel's.");
        }

        /// <summary>
        /// The refusal the code's duel, read at the moment, gives the player, in <see cref="DuelJoinRefusal"/>'s order; None when
        /// they play it second: it waits for a friend, or they took it and their attempt is open, and no other attempt of theirs
        /// is. A code whose first result is not in yet was never shown, so it is no code; one whose first player deleted their
        /// online data is no code any more; and between two players one of whom blocked the other, which neither is told, it is
        /// none either.
        /// </summary>
        private async Task<Option<DuelJoinRefusal>> JoinRefusalOfAsync(DuelId duel, DuelState state, DuelRecord record)
        {
            Option<DuelSeat> seat = state.SeatOf(_player);
            if (state.Progress is DuelProgress.FirstPlaying or DuelProgress.Withdrawn
                || !state.First.Who.TryGet(out DuelOpponent? first)
                || (!seat.HasValue && (record.HasBlocked(first.Player) || (await _store.RecordAsync(first.Player)).Value.HasBlocked(_player))))
            {
                return Option.Some(DuelJoinRefusal.UnknownCode);
            }

            if (seat.TryGet(out DuelSeat own) && own == DuelSeat.First)
            {
                return Option.Some(DuelJoinRefusal.OwnCode);
            }

            if (state.Progress is DuelProgress.Ended || (state.Progress is DuelProgress.SecondPlaying && !seat.HasValue))
            {
                return Option.Some(DuelJoinRefusal.Taken);
            }

            if (state.Progress is DuelProgress.Unanswered)
            {
                return Option.Some(DuelJoinRefusal.Expired);
            }

            return record.Open.TryGet(out OpenAttempt? open) && !open.Duel.Equals(duel)
                ? Option.Some(DuelJoinRefusal.AttemptOpen)
                : Option.None<DuelJoinRefusal>();
        }

        /// <summary>
        /// The player's open attempt in the friend duel they took, opened in their record first when it lists none; None when
        /// another call changed the record before that write.
        /// </summary>
        private async Task<Option<DuelAttemptAnswer>> ResumeFriendAsync(Stored<DuelRecord> record, StoredDuel duel)
        {
            bool isListed = record.Value.Open.HasValue
                || (await _store.TryWriteRecordAsync(_player, record, record.Value.Opening(new OpenAttempt(duel.Duel, DuelSeat.Second)))).HasValue;
            return isListed ? Option.Some(DuelAttemptAnswer.Of(duel, DuelSeat.Second)) : Option.None<DuelAttemptAnswer>();
        }

        /// <summary>
        /// The friend duel taken by the player under the lock it was read with, and their attempt opened; None when another call
        /// changed the duel first, or opened another attempt of the player's.
        /// </summary>
        private async Task<Option<DuelAttemptAnswer>> TakeFriendAsync(Stored<DuelRecord> record, StoredDuel read, DuelState state, DateTimeOffset now)
        {
            var me = new DuelSide(_player, await _badges.GetAsync(), RatingAt(record.Value, now));
            return state.TakenBy(me, now).TryGet(out DuelState? taken)
                && (await _store.TryWriteDuelAsync(read.Duel, read.State, taken, Option.None<SentRecord>())).TryGet(out Stored<DuelState>? claimed)
                    ? await KeepAsync(record, new OpenAttempt(read.Duel, DuelSeat.Second), read with { State = claimed }, state)
                    : Option.None<DuelAttemptAnswer>();
        }

        /// <summary>
        /// The attempt written into the player's record as their open one. None when another call of the player opened another
        /// attempt first: the duel then goes back as it was before this call (<paramref name="undone"/>), so that a claimed
        /// result waits again, and a new duel is withdrawn, as nobody will play it. A record that holds this very attempt already,
        /// as a second call with the same friend's code leaves it (<see cref="ResumeFriendAsync"/>), keeps it.
        /// </summary>
        private async Task<Option<DuelAttemptAnswer>> KeepAsync(Stored<DuelRecord> read, OpenAttempt attempt, StoredDuel duel, DuelState undone)
        {
            Stored<DuelRecord> record = read;
            for (int pass = 1; pass <= RecordWriteAttempts; pass++)
            {
                if (pass > 1)
                {
                    record = await _store.RecordAsync(_player);
                }

                bool hasOpen = record.Value.Open.TryGet(out OpenAttempt? open);
                if (hasOpen && open != attempt)
                {
                    await UndoAsync(duel, undone);
                    return Option.None<DuelAttemptAnswer>();
                }

                if (hasOpen || (await _store.TryWriteRecordAsync(_player, record, record.Value.Opening(attempt))).HasValue)
                {
                    return Option.Some(DuelAttemptAnswer.Of(duel, attempt.Seat));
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
            RecordChange followed = await _records.FollowAsync(_player, new[] { new DuelAt(duel.Duel, state) }, seen: seat == DuelSeat.Second);
            if (seat == DuelSeat.First)
            {
                return SubmitDuelAnswer.Waited(DuelWaitingAnswer.Of(duel.Duel, state));
            }

            await FollowOpponentsAsync(new[] { duel });
            DuelRecord record = followed.Record.Value;
            KeptDuel result = record.ResultIn(duel.Duel).TryGet(out KeptDuel? kept)
                ? kept
                : throw new InvalidOperationException("The player's record did not list the duel whose attempt they sent.");
            return SubmitDuelAnswer.Ended(DuelResultAnswer.Of(result, record), duel.FirstRecord);
        }

        /// <summary>The player's rating at the moment, its deviation grown with the time since its last change, as a new attempt keeps it.</summary>
        private static DuelRating RatingAt(DuelRecord record, DateTimeOffset now) =>
            record.Rating with { Deviation = DuelRatings.DeviationAt(record.Rating, record.Changed, now) };

        private DuelSeat SeatIn(DuelState state) =>
            state.SeatOf(_player).TryGet(out DuelSeat seat) ? seat : throw new InvalidOperationException("The player is not one of the duel's players.");

        /// <summary>What a try to start came to, its attempt kept or overtaken (<see cref="KeepAsync"/>).</summary>
        private static Tried TriedBy(Option<DuelAttemptAnswer> kept) =>
            kept.TryGet(out DuelAttemptAnswer? attempt) ? new Tried.Answered(StartDuelAnswer.Playing(attempt)) : new Tried.Overtaken();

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
            /// <summary>To open an attempt: a record the player does not have yet is written, so that the write that opens the attempt carries a lock.</summary>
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
