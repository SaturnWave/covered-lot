using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The duels' store (docs/duel-server.md section 1): each player's duel record with their row of the rating board, the
    /// league record that holds their name, the duels' items and the friend duels' codes (<see cref="DuelItems"/>). A write
    /// under a write lock fails when another call wrote the value first, as in Cloud Save; a duel's state is always written
    /// under its lock, so two calls never both change a duel. <see cref="CloudDuelStore"/> is the module's; the tests use a
    /// stand-in.
    /// </summary>
    public interface IDuelStore
    {
        /// <summary>The player's duel record with its write lock; <see cref="DuelRecord.New"/> with no lock before its first write.</summary>
        Task<Stored<DuelRecord>> RecordAsync(string player);

        /// <summary>
        /// Writes the player's duel record under the lock it was read with, unconditionally when it had none, and with it their
        /// row of the rating board when the change gives another one (<see cref="DuelRecord.BoardRow"/>), both or neither; the
        /// record as written with its new lock, or None when another call wrote it first.
        /// </summary>
        Task<Option<Stored<DuelRecord>>> TryWriteRecordAsync(string player, Stored<DuelRecord> read, DuelRecord changed);

        /// <summary>Deletes the player's duel record and their row of the rating board; done as well when they have neither.</summary>
        Task DeleteRecordAsync(string player);

        /// <summary>The player's league record, which holds their name, with its write lock; <see cref="LeagueRecord.None"/> with no lock before its first write.</summary>
        Task<Stored<LeagueRecord>> LeagueRecordAsync(string player);

        /// <summary>Writes the player's league record under the lock it was read with, unconditionally when it had none; false when another call wrote it first.</summary>
        Task<bool> TryWriteLeagueRecordAsync(string player, Stored<LeagueRecord> read, LeagueRecord changed);

        /// <summary>The duel's item: its state with its write lock, its board and the records sent; None when there is no item.</summary>
        Task<Option<StoredDuel>> DuelAsync(DuelId duel);

        /// <summary>Writes a new duel's item, its state, its board and its searched keys in one batch; the state with its write lock.</summary>
        Task<Stored<DuelState>> CreateDuelAsync(DuelId duel, DuelState state, PoolBoard board);

        /// <summary>
        /// Writes the duel's changed state and its searched keys in one batch under the state's lock, with the record a seat
        /// sent when one is given; the state as written with its new lock, or None when another call wrote it first.
        /// </summary>
        Task<Option<Stored<DuelState>>> TryWriteDuelAsync(DuelId duel, Stored<DuelState> read, DuelState changed, Option<SentRecord> sent);

        /// <summary>Deletes the record the seat sent from the duel's item; done as well when there is none.</summary>
        Task DeleteSentRecordAsync(DuelId duel, DuelSeat seat);

        /// <summary>Deletes the duel's item; done as well when it is gone.</summary>
        Task DeleteDuelAsync(DuelId duel);

        /// <summary>The friend duel the code leads to; None when no duel has the code.</summary>
        Task<Option<DuelId>> DuelOfCodeAsync(FriendCode code);

        /// <summary>Writes the item that leads from the friend duel's code to the duel.</summary>
        Task WriteCodeAsync(FriendCode code, DuelId duel);

        /// <summary>Deletes the item of the friend duel's code; done as well when it is gone.</summary>
        Task DeleteCodeAsync(FriendCode code);

        /// <summary>
        /// The rated duels whose first result has waited since the moment given or later, the oldest first, at most
        /// <see cref="DuelItems.MostFound"/>, each with its state's write lock, as the index on the waiting key finds them.
        /// </summary>
        Task<IReadOnlyList<FoundDuel>> WaitingSinceAsync(DateTimeOffset from);

        /// <summary>
        /// The duels whose due key is the moment given or earlier (<see cref="DuelState.DueKey"/>), the longest due first, at most
        /// <see cref="DuelItems.MostFound"/>, each with its state's write lock, as the index on the due key finds them. The index
        /// follows the writes about a second late, so a duel just written or deleted may still be found as it was.
        /// </summary>
        Task<IReadOnlyList<FoundDuel>> DueAsync(DateTimeOffset now);

        /// <summary>
        /// The players on the rating board whose rating is the one given or lower and whose last rated duel ended at the moment
        /// given or later, the highest rating first, at most as many as asked for, as the board's index finds them.
        /// </summary>
        Task<IReadOnlyList<RatedPlayer>> RatedUpToAsync(int rating, DateTimeOffset since, int most);

        /// <summary>As <see cref="RatedUpToAsync"/>, the players whose rating is higher than the one given, the lowest rating first.</summary>
        Task<IReadOnlyList<RatedPlayer>> RatedAboveAsync(int rating, DateTimeOffset since, int most);
    }

    /// <summary>A duel's item as read: the duel, its state with its write lock, its board, and the record each seat sent, None before it sent one.</summary>
    public sealed record StoredDuel(DuelId Duel, Stored<DuelState> State, PoolBoard Board, Option<string> FirstRecord, Option<string> SecondRecord)
    {
        /// <summary>The record the seat sent; None before it sent one.</summary>
        public Option<string> RecordOf(DuelSeat seat) => seat switch
        {
            DuelSeat.First => FirstRecord,
            DuelSeat.Second => SecondRecord,
            _ => throw new ArgumentOutOfRangeException(nameof(seat), seat, "Not a seat of a duel."),
        };
    }

    /// <summary>A duel a search found, with its state and the state's write lock.</summary>
    public sealed record FoundDuel(DuelId Duel, Stored<DuelState> State);

    /// <summary>A player a search of the rating board found, with their row.</summary>
    public sealed record RatedPlayer(string Player, BoardRow Row);

    /// <summary>The record of a seat's attempt, as the player sent it, which the duel's item keeps with the result it gave.</summary>
    public sealed record SentRecord(DuelSeat Seat, string Json);
}
