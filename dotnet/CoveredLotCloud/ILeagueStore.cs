using System.Collections.Generic;
using System.Threading.Tasks;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The league's store (docs/league-server.md): each player's league record beside their daily record, the periods'
    /// join counts in parts with the hourly cleanup's mark, and the groups' entries, each member's under their player id. A
    /// player's call reaches its own player's, and the records of the members of a group it closes; the module's endpoints
    /// take the caller's id from their token. A write under a write lock gives false when
    /// another call wrote the value first, as in Cloud Save. <see cref="CloudLeagueStore"/> is the module's; the tests use a
    /// stand-in.
    /// </summary>
    public interface ILeagueStore
    {
        /// <summary>The player's league record, with its write lock, none before its first write, and their daily record, in one read.</summary>
        Task<LeaguePlayer> PlayerAsync(string player);

        /// <summary>Writes the player's record under the lock it was read with, unconditionally when it had none; false when another call wrote it first.</summary>
        Task<bool> TryWritePlayerAsync(string player, Stored<LeagueRecord> read, LeagueRecord changed);

        /// <summary>The period's join count, every part with its write lock; a part never written reads as zero with no lock.</summary>
        Task<JoinParts> JoinPartsAsync(LeaguePeriod period);

        /// <summary>Writes the part under the lock it was read with, unconditionally when it had none; false when another call wrote it first.</summary>
        Task<bool> TryWriteJoinPartAsync(LeaguePeriod period, PartNumber part, Stored<JoinPart> read, JoinPart changed);

        /// <summary>Every member's entry in the group, by their key; none when the group has no item yet.</summary>
        Task<IReadOnlyList<LeagueMember>> MembersAsync(LeagueGroup group);

        /// <summary>The player's entry in the group; None when they have none.</summary>
        Task<Option<LeagueEntry>> EntryAsync(LeagueGroup group, string player);

        /// <summary>Writes the player's entry in the group, unconditionally: only the player's own calls write it.</summary>
        Task WriteEntryAsync(LeagueGroup group, string player, LeagueEntry entry);

        /// <summary>Deletes the player's entry in the group; nothing to do when the group's item or the entry is gone already.</summary>
        Task DeleteEntryAsync(LeagueGroup group, string player);

        /// <summary>Deletes the group's item with every entry in it; nothing to do when it is gone already.</summary>
        Task DeleteGroupAsync(LeagueGroup group);

        /// <summary>The hourly cleanup's mark in the period's join item; <see cref="CloseMark.First"/> before its first close there.</summary>
        Task<CloseMark> CloseMarkAsync(LeaguePeriod period);

        /// <summary>Writes the cleanup's mark in the period's join item, unconditionally: only the cleanup writes it.</summary>
        Task WriteCloseMarkAsync(LeaguePeriod period, CloseMark mark);

        /// <summary>Deletes the period's join item, its parts and the cleanup's mark with it; nothing to do when it is gone already.</summary>
        Task DeleteJoinCountAsync(LeaguePeriod period);
    }

    /// <summary>A player as the league reads them: their league record with its write lock, and their daily record.</summary>
    public sealed record LeaguePlayer(Stored<LeagueRecord> Record, PlayerDaily Daily);

    /// <summary>A group's member: their key, their player id, which no answer carries, and their entry.</summary>
    public sealed record LeagueMember(string Key, LeagueEntry Entry);
}
