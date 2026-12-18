using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CoveredLotCloud;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Cloud Save as the league uses it, kept in memory, beside the daily's (<see cref="MemoryDailyCloud"/>), whose player
    /// records it reads: each player's league record, the periods' join counts in parts with the cleanup's marks, and the
    /// groups' entries, every player's calls sharing them. Each write gives the value a new write lock; a write that
    /// carries another lock than the value's is refused, and one that carries none is unconditional, as in Cloud Save. A
    /// test can have another call write between a call's read and its write, have each call take time, and read the
    /// calls' reads, writes and deletes in order.
    /// </summary>
    internal sealed class MemoryLeagueCloud : ILeagueStore
    {
        private readonly MemoryDailyCloud _daily;
        private readonly Dictionary<string, Stored<LeagueRecord>> _records = new(StringComparer.Ordinal);
        private readonly Dictionary<(string Item, PartNumber Part), Stored<JoinPart>> _joinParts = new();
        private readonly Dictionary<string, SortedDictionary<string, LeagueEntry>> _groups = new(StringComparer.Ordinal);
        private readonly Dictionary<string, CloseMark> _marks = new(StringComparer.Ordinal);
        private readonly Queue<Action> _beforeRecordWrites = new();
        private readonly Queue<Action<PartNumber>> _beforeJoinWrites = new();
        private readonly List<string> _calls = new();
        private int _locksGiven;
        private Action _eachCall = () => { };

        public MemoryLeagueCloud(MemoryDailyCloud daily) => _daily = daily;

        /// <summary>
        /// Every read, write and delete the calls made, in order, each as "read", "write" or "delete", what it reached, and
        /// the item's name: "read player p1", "write record p1", "read join test-league-week-2026-12-14",
        /// "write join test-league-week-2026-12-14 part-3", "read members test-league-week-2026-12-14-g0000",
        /// "read entry test-league-month-2026-12-g0000 p1", "write entry … p1", "delete entry … p1",
        /// "delete group test-league-week-2026-12-07-g0000", "read mark test-league-week-2026-12-07",
        /// "write mark test-league-week-2026-12-07 1", "delete join test-league-week-2026-12-07".
        /// </summary>
        public IReadOnlyList<string> Calls => _calls;

        /// <summary>The player's league record; <see cref="LeagueRecord.None"/> when they have none.</summary>
        public LeagueRecord RecordOf(string player) =>
            _records.TryGetValue(player, out Stored<LeagueRecord>? record) ? record.Value : LeagueRecord.None;

        /// <summary>The group's members, by their keys in ordinal order; none for a group without an item.</summary>
        public IReadOnlyList<LeagueMember> MembersOf(LeagueGroup group) =>
            _groups.TryGetValue(LeagueItems.OfGroup(group), out SortedDictionary<string, LeagueEntry>? entries)
                ? entries.Select(entry => new LeagueMember(entry.Key, entry.Value)).ToList()
                : Array.Empty<LeagueMember>();

        /// <summary>The period's join count: its parts added up.</summary>
        public int JoinedIn(LeaguePeriod period) =>
            PartNumber.All.Sum(part => _joinParts.TryGetValue((LeagueItems.OfPeriod(period), part), out Stored<JoinPart>? stored) ? stored.Value.Joined : 0);

        /// <summary>Whether the period's join item holds anything: a part or the cleanup's mark.</summary>
        public bool HasJoinItem(LeaguePeriod period)
        {
            string item = LeagueItems.OfPeriod(period);
            return _marks.ContainsKey(item) || _joinParts.Keys.Any(key => key.Item == item);
        }

        /// <summary>The cleanup's mark in the period's join item; None when there is none.</summary>
        public Option<CloseMark> MarkOf(LeaguePeriod period) =>
            _marks.TryGetValue(LeagueItems.OfPeriod(period), out CloseMark? mark) ? Option.Some(mark) : Option.None<CloseMark>();

        /// <summary>Has each call do this as well from now on, after it is counted: a test's clock moving on, say.</summary>
        public void OnEachCall(Action call) => _eachCall = call;

        /// <summary>Has another call write, once, right before the next write of any player's league record.</summary>
        public void BeforeNextRecordWrite(Action write) => _beforeRecordWrites.Enqueue(write);

        /// <summary>Has another call write, once, right before the next write of any part of any join count; it is given the part that write names.</summary>
        public void BeforeNextJoinWrite(Action<PartNumber> write) => _beforeJoinWrites.Enqueue(write);

        /// <summary>Another call's change of the player's league record, as the close's write of a result would be.</summary>
        public void ChangeRecord(string player, Func<LeagueRecord, LeagueRecord> change) => _records[player] = Stamped(change(RecordOf(player)));

        /// <summary>Another call's arrival through a part of the period's join count.</summary>
        public void JoinThrough(LeaguePeriod period, PartNumber part)
        {
            (string Item, PartNumber Part) key = (LeagueItems.OfPeriod(period), part);
            JoinPart read = _joinParts.TryGetValue(key, out Stored<JoinPart>? stored) ? stored.Value : JoinPart.Zero;
            _joinParts[key] = Stamped(read.WithOneMore());
        }

        /// <summary>Another member's entry written in the group.</summary>
        public void WriteEntry(LeagueGroup group, string member, LeagueEntry entry) => EntriesOf(LeagueItems.OfGroup(group))[member] = entry;

        public Task<LeaguePlayer> PlayerAsync(string player)
        {
            Call("read player " + player);
            Stored<LeagueRecord> record = _records.TryGetValue(player, out Stored<LeagueRecord>? stored)
                ? stored
                : new Stored<LeagueRecord>(LeagueRecord.None, null);
            return Task.FromResult(new LeaguePlayer(record, _daily.RecordOf(player)));
        }

        public Task<bool> TryWritePlayerAsync(string player, Stored<LeagueRecord> read, LeagueRecord changed)
        {
            if (_beforeRecordWrites.Count > 0)
            {
                _beforeRecordWrites.Dequeue()();
            }

            Call("write record " + player);
            string? current = _records.TryGetValue(player, out Stored<LeagueRecord>? stored) ? stored.WriteLock : null;
            if (!Takes(read.WriteLock, current))
            {
                return Task.FromResult(false);
            }

            _ = LeagueRecord.FromJson(changed.ToJson());
            _records[player] = Stamped(changed);
            return Task.FromResult(true);
        }

        public Task<JoinParts> JoinPartsAsync(LeaguePeriod period)
        {
            string item = LeagueItems.OfPeriod(period);
            Call("read join " + item);
            List<Stored<JoinPart>> parts = PartNumber.All
                .Select(part => _joinParts.TryGetValue((item, part), out Stored<JoinPart>? stored) ? stored : new Stored<JoinPart>(JoinPart.Zero, null))
                .ToList();
            return Task.FromResult(new JoinParts(parts));
        }

        public Task<bool> TryWriteJoinPartAsync(LeaguePeriod period, PartNumber part, Stored<JoinPart> read, JoinPart changed)
        {
            if (_beforeJoinWrites.Count > 0)
            {
                _beforeJoinWrites.Dequeue()(part);
            }

            string item = LeagueItems.OfPeriod(period);
            Call("write join " + item + " " + JoinParts.KeyOf(part));
            string? current = _joinParts.TryGetValue((item, part), out Stored<JoinPart>? stored) ? stored.WriteLock : null;
            if (!Takes(read.WriteLock, current))
            {
                return Task.FromResult(false);
            }

            _joinParts[(item, part)] = Stamped(changed);
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<LeagueMember>> MembersAsync(LeagueGroup group)
        {
            Call("read members " + LeagueItems.OfGroup(group));
            return Task.FromResult(MembersOf(group));
        }

        public Task<Option<LeagueEntry>> EntryAsync(LeagueGroup group, string player)
        {
            string item = LeagueItems.OfGroup(group);
            Call("read entry " + item + " " + player);
            return Task.FromResult(_groups.TryGetValue(item, out SortedDictionary<string, LeagueEntry>? entries) && entries.TryGetValue(player, out LeagueEntry? entry)
                ? Option.Some(entry)
                : Option.None<LeagueEntry>());
        }

        public Task WriteEntryAsync(LeagueGroup group, string player, LeagueEntry entry)
        {
            string item = LeagueItems.OfGroup(group);
            Call("write entry " + item + " " + player);
            EntriesOf(item)[player] = LeagueEntry.FromJson(entry.ToJson());
            return Task.CompletedTask;
        }

        public Task DeleteEntryAsync(LeagueGroup group, string player)
        {
            string item = LeagueItems.OfGroup(group);
            Call("delete entry " + item + " " + player);
            if (_groups.TryGetValue(item, out SortedDictionary<string, LeagueEntry>? entries))
            {
                entries.Remove(player);
            }

            return Task.CompletedTask;
        }

        public Task DeleteGroupAsync(LeagueGroup group)
        {
            string item = LeagueItems.OfGroup(group);
            Call("delete group " + item);
            _groups.Remove(item);
            return Task.CompletedTask;
        }

        public Task<CloseMark> CloseMarkAsync(LeaguePeriod period)
        {
            string item = LeagueItems.OfPeriod(period);
            Call("read mark " + item);
            return Task.FromResult(_marks.TryGetValue(item, out CloseMark? mark) ? mark : CloseMark.First);
        }

        public Task WriteCloseMarkAsync(LeaguePeriod period, CloseMark mark)
        {
            string item = LeagueItems.OfPeriod(period);
            Call("write mark " + item + " " + mark.Group.ToString(CultureInfo.InvariantCulture));
            _marks[item] = CloseMark.FromJson(mark.ToJson());
            return Task.CompletedTask;
        }

        public Task DeleteJoinCountAsync(LeaguePeriod period)
        {
            string item = LeagueItems.OfPeriod(period);
            Call("delete join " + item);
            _marks.Remove(item);
            foreach (PartNumber part in PartNumber.All)
            {
                _joinParts.Remove((item, part));
            }

            return Task.CompletedTask;
        }

        private void Call(string call)
        {
            _calls.Add(call);
            _eachCall();
        }

        private SortedDictionary<string, LeagueEntry> EntriesOf(string item)
        {
            if (!_groups.TryGetValue(item, out SortedDictionary<string, LeagueEntry>? entries))
            {
                entries = new SortedDictionary<string, LeagueEntry>(StringComparer.Ordinal);
                _groups.Add(item, entries);
            }

            return entries;
        }

        private Stored<T> Stamped<T>(T value) => new(value, (++_locksGiven).ToString(CultureInfo.InvariantCulture));

        /// <summary>Whether a write that carries the lock is taken by a value whose lock is the current one: always when it carries none.</summary>
        private static bool Takes(string? carried, string? current) => carried is null || string.Equals(carried, current, StringComparison.Ordinal);
    }
}
