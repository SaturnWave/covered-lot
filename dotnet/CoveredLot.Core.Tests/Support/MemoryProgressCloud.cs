using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLotCloud;
using Newtonsoft.Json.Linq;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// Cloud Save as the copies of players' progress use it, kept in memory: each player's copy as the JSON the module stores,
    /// and their badge. Each write gives the copy a new write lock; a write that carries another lock than the copy's is refused,
    /// and one that carries none is unconditional, as in Cloud Save. A test can have another call write between a call's read and
    /// its write, and read the calls' reads and writes in order.
    /// </summary>
    internal sealed class MemoryProgressCloud : IProgressCopyStore
    {
        private readonly Dictionary<string, Stored<string>> _copies = new(StringComparer.Ordinal);
        private readonly Dictionary<string, PlayerBadge> _badges = new(StringComparer.Ordinal);
        private readonly Queue<Action> _beforeWrites = new();
        private readonly List<string> _calls = new();
        private int _locksGiven;

        /// <summary>Every read and write the calls made, in order: "read p1", "write p1".</summary>
        public IReadOnlyList<string> Calls => _calls;

        /// <summary>The copy kept for the player, in its own text; None while there is none.</summary>
        public Option<string> CopyOf(string player) =>
            _copies.TryGetValue(player, out Stored<string>? kept)
                ? Option.Some(ProgressCopyJson.Write(StoredCopy.FromJson(JToken.Parse(kept.Value))))
                : Option.None<string>();

        /// <summary>The player's name and sign, as another call of theirs keeps them.</summary>
        public void Name(string player, PlayerBadge badge) => _badges[player] = badge;

        /// <summary>Another call's write of the player's copy.</summary>
        public void Keep(string player, ProgressCopy copy) => Store(player, StoredCopy.ToJson(copy).ToString());

        /// <summary>The player's data is deleted with their account.</summary>
        public void Delete(string player)
        {
            _ = _copies.Remove(player);
            _ = _badges.Remove(player);
        }

        /// <summary>A stored item of any shape in the place of the player's copy.</summary>
        public void Store(string player, string json) =>
            _copies[player] = new Stored<string>(json, (++_locksGiven).ToString(CultureInfo.InvariantCulture));

        /// <summary>Has another call write, once, right before the next write of any player's copy.</summary>
        public void BeforeNextWrite(Action write) => _beforeWrites.Enqueue(write);

        public Task<CopiedPlayer> PlayerAsync(string player)
        {
            _calls.Add("read " + player);
            Stored<Option<ProgressCopy>> copy = _copies.TryGetValue(player, out Stored<string>? kept)
                ? new Stored<Option<ProgressCopy>>(Option.Some(StoredCopy.FromJson(JToken.Parse(kept.Value))), kept.WriteLock)
                : new Stored<Option<ProgressCopy>>(Option.None<ProgressCopy>(), null);
            Option<PlayerBadge> badge = _badges.TryGetValue(player, out PlayerBadge known) ? Option.Some(known) : Option.None<PlayerBadge>();
            return Task.FromResult(new CopiedPlayer(copy, badge));
        }

        public Task<bool> TryWriteAsync(string player, Stored<Option<ProgressCopy>> read, ProgressCopy changed)
        {
            _calls.Add("write " + player);
            if (_beforeWrites.TryDequeue(out Action? other))
            {
                other();
            }

            string? held = _copies.TryGetValue(player, out Stored<string>? kept) ? kept.WriteLock : null;
            if (read.WriteLock != null && read.WriteLock != held)
            {
                return Task.FromResult(false);
            }

            Keep(player, changed);
            return Task.FromResult(true);
        }
    }
}
