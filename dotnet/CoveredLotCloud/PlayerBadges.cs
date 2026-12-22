using System;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// One caller's badge, the name and the sign that stand for them before other players (Q101, Q199). Their league record
    /// holds it (docs/league-server.md section 2), and every other place that shows it keeps a copy: a league group's entry,
    /// written again at their next GetLeague; a duel, from the moment their attempt in it opens; and their duel record, for
    /// the rating board, which ChooseSign writes as well.
    /// </summary>
    public sealed class PlayerBadges
    {
        /// <summary>How many times a call writes a record when other calls keep changing it between read and write.</summary>
        public const int WriteAttempts = 3;

        private readonly IDuelStore _store;

        /// <summary>The caller's player id, which the endpoint took from their token.</summary>
        private readonly string _player;

        private readonly LeagueNames _names;

        public PlayerBadges(IDuelStore store, string player, LeagueNames names)
        {
            _store = store;
            _player = player;
            _names = names;
        }

        /// <summary>The badge the player's league record holds, its name drawn and kept there first when it holds none (docs/duel-server.md section 8).</summary>
        public Task<PlayerBadge> GetAsync() => KeptAsync(record => record);

        /// <summary>
        /// ChooseSign: the sign by its name, or none for "none" (<see cref="LeagueAnswerJson.ChoiceOf"/>), kept beside the
        /// player's name, which is drawn first when no call has named them yet, and shown on the rating board from now on.
        /// A call that fails between the two writes is mended by the next choice of the same sign. Throws for a word that
        /// names no sign.
        /// </summary>
        public async Task ChooseSignAsync(string choice)
        {
            Option<PlayerSign> sign = StoredJson.ChoiceNamed(choice, "The choice of a sign");
            await ShowOnBoardAsync(await KeptAsync(record => record.WithSign(sign)));
        }

        /// <summary>The badge in the player's league record after the change, which is given a named record; written unless nothing changed.</summary>
        private async Task<PlayerBadge> KeptAsync(Func<LeagueRecord, LeagueRecord> change)
        {
            for (int attempt = 1; attempt <= WriteAttempts; attempt++)
            {
                Stored<LeagueRecord> read = await _store.LeagueRecordAsync(_player);
                LeagueRecord named = read.Value.Badge.HasValue ? read.Value : read.Value.Named(_names.Draw());
                LeagueRecord changed = change(named);
                if (ReferenceEquals(changed, read.Value) || await _store.TryWriteLeagueRecordAsync(_player, read, changed))
                {
                    return changed.Badge.TryGet(out PlayerBadge badge)
                        ? badge
                        : throw new InvalidOperationException("A named league record has a badge.");
                }
            }

            throw new InvalidOperationException("Other calls changed the player's league record before every write of their badge.");
        }

        /// <summary>The badge kept in the player's duel record, which the rating board shows; a player who never duelled has none, and is on no board.</summary>
        private async Task ShowOnBoardAsync(PlayerBadge badge)
        {
            for (int attempt = 1; attempt <= WriteAttempts; attempt++)
            {
                Stored<DuelRecord> read = await _store.RecordAsync(_player);
                DuelRecord changed = read.Value.Showing(badge);
                bool neverDuelled = read.WriteLock is null;
                if (neverDuelled || ReferenceEquals(changed, read.Value) || (await _store.TryWriteRecordAsync(_player, read, changed)).HasValue)
                {
                    return;
                }
            }

            throw new InvalidOperationException("Other calls changed the player's duel record before every write of their badge.");
        }
    }
}
