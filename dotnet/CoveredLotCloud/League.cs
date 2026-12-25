using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLotCloud
{
    /// <summary>
    /// The league's server side for one player's call (docs/league-server.md). GetLeague joins the player to the week's and
    /// the month's group once they have a counted daily in the period (Q188, Q189), keeps their entries' points equal to
    /// what their daily record gives, and answers the week's standings, the month's when asked, and the closed periods'
    /// results not shown before. Once a period is final, the first member back closes their group (<see cref="LeagueClose"/>)
    /// and is answered their result. LeaveLeague takes the player's entries out of this period's groups (Q190); DeleteMyData
    /// takes them out of every group their record lists. Today is the server's UTC day.
    /// A day's first try can end before midnight UTC and reach the server after it. So a player who has been in the league
    /// before is also joined to the period before today's until its places are final, when a counted daily of theirs in it came
    /// too late for any other call.
    /// A join writes the period's join count first, then the player's record, then their entry. A call that fails between
    /// them leaves an arrival counted for no one, which only makes a group a player short, or a record with a group and no
    /// entry, which the player's next call writes. In the period before today's the entry goes before the record, as no later
    /// call writes it: left without its record, it counts for nothing and goes with its group. A failed call is no answer; the
    /// phone asks again.
    /// </summary>
    public sealed class League
    {
        /// <summary>How many times the player's record is written when another call keeps changing it between read and write.</summary>
        public const int PlayerWriteAttempts = 3;

        /// <summary>
        /// How many times a join tries to write a part of the period's join count when other calls keep writing the part it
        /// chose between its read and its write. After each such conflict it waits a little and tries another part (Q185).
        /// </summary>
        public const int JoinWriteAttempts = 10;

        private static readonly IReadOnlyList<LeagueKind> Kinds = new[] { LeagueKind.Weekly, LeagueKind.Monthly };

        private readonly ILeagueStore _store;

        /// <summary>The caller's player id, which the endpoint took from their token: their key in each group they are in.</summary>
        private readonly string _player;

        private readonly TimeProvider _clock;
        private readonly IPartSpread _spread;
        private readonly LeagueNames _names;
        private readonly LeagueClose _close;

        public League(ILeagueStore store, string player, TimeProvider clock, IPartSpread spread, LeagueNames names)
        {
            _store = store;
            _player = player;
            _clock = clock;
            _spread = spread;
            _names = names;
            _close = new LeagueClose(store);
        }

        /// <summary>
        /// GetLeague: the player's groups of final periods closed first, as the first member back closes each; then the
        /// player joined to each open period they have a counted daily in, their entries' points kept, the week's table, the
        /// month's when asked for (Q189), and the results not shown before. Without the month's table, the call still keeps the
        /// player's month entry, reading that entry alone.
        /// </summary>
        public async Task<GetLeagueAnswer> GetAsync(bool withMonth)
        {
            DateTimeOffset now = _clock.GetUtcNow();
            DailyDay today = DailyDay.Of(now);
            LeaguePlayer read = await _store.PlayerAsync(_player);
            List<LeagueGroup> closed = read.Record.Value.Groups.Where(group => group.Period.FinalAt <= now).ToList();
            foreach (LeagueGroup group in closed)
            {
                await _close.CloseAsync(group);
            }

            Settled settled = await SettleAsync(now, closed.Count == 0 ? Option.Some(read) : Option.None<LeaguePlayer>(), closed);
            LeagueTableAnswer week = await TableAsync(settled, LeaguePeriod.Of(LeagueKind.Weekly, today), today);
            LeaguePeriod month = LeaguePeriod.Of(LeagueKind.Monthly, today);
            if (withMonth)
            {
                return GetLeagueAnswer.Of(week, Option.Some(await TableAsync(settled, month, today)), settled.Shown);
            }

            await KeepOwnEntryAsync(settled, month);
            return GetLeagueAnswer.Of(week, Option.None<LeagueTableAnswer>(), settled.Shown);
        }

        /// <summary>
        /// LeaveLeague: the player's entries taken out of this period's groups (Q190). Their record keeps its groups, so that
        /// coming back puts them in the same groups, and its results, which are theirs.
        /// </summary>
        public async Task LeaveAsync()
        {
            DailyDay today = DailyDay.Today(_clock);
            LeagueRecord record = (await _store.PlayerAsync(_player)).Record.Value;
            foreach (LeagueKind kind in Kinds)
            {
                if (record.GroupIn(LeaguePeriod.Of(kind, today)).TryGet(out LeagueGroup? group))
                {
                    await _store.DeleteEntryAsync(group, _player);
                }
            }
        }

        /// <summary>DeleteMyData's part: the player's entries taken out of every group their record lists, before the record goes with the rest of their data.</summary>
        public async Task DeleteEntriesAsync()
        {
            LeagueRecord record = (await _store.PlayerAsync(_player)).Record.Value;
            foreach (LeagueGroup group in record.Groups)
            {
                await _store.DeleteEntryAsync(group, _player);
            }
        }

        /// <summary>
        /// The player's record as written with the groups this call closed taken off when they closed without the player in
        /// them, the player joined to each period they join now (<see cref="PeriodsToJoin"/>), and every result not shown before
        /// marked shown; with their daily record, and the results to show. The call's first read serves the first pass when
        /// no close followed it. A call counts its arrival in a period once, however many times its write of the record
        /// meets another call's. The name drawn for the call is kept only by a record that has none.
        /// </summary>
        private async Task<Settled> SettleAsync(DateTimeOffset now, Option<LeaguePlayer> firstRead, IReadOnlyCollection<LeagueGroup> closed)
        {
            DailyDay today = DailyDay.Of(now);
            LeagueName drawn = _names.Draw();
            var joined = new List<LeagueGroup>();
            for (int pass = 1; pass <= PlayerWriteAttempts; pass++)
            {
                LeaguePlayer player = pass == 1 && firstRead.TryGet(out LeaguePlayer? first) ? first : await _store.PlayerAsync(_player);
                LeagueRecord changed = player.Record.Value.Without(closed);
                foreach (LeaguePeriod period in PeriodsToJoin(player, now))
                {
                    LeagueGroup? group = joined.FirstOrDefault(earlier => earlier.Period == period);
                    if (group is null)
                    {
                        group = await JoinAsync(period);
                        joined.Add(group);
                    }

                    changed = changed.Joining(group, drawn);
                    if (!period.Contains(today))
                    {
                        await _store.WriteEntryAsync(group, _player, changed.EntryIn(period, player.Daily.PointsIn(period)));
                    }
                }

                IReadOnlyList<LeagueResult> shown = changed.Unseen;
                if (shown.Count > 0)
                {
                    changed = changed.WithEveryResultSeen();
                }

                bool isUnchanged = ReferenceEquals(changed, player.Record.Value);
                if (isUnchanged || await _store.TryWritePlayerAsync(_player, player.Record, changed))
                {
                    return new Settled(changed, player.Daily, shown);
                }
            }

            throw new InvalidOperationException("Another call changed the player's league record before every write.");
        }

        /// <summary>
        /// The periods the player joins now: those of today that they have a counted daily in and no group yet; and the ones
        /// before them that are not final, for a player who has been in the league for longer. One who has only just come to
        /// it starts with today's, whatever they played before.
        /// </summary>
        private static IEnumerable<LeaguePeriod> PeriodsToJoin(LeaguePlayer player, DateTimeOffset now)
        {
            LeagueRecord record = player.Record.Value;
            IEnumerable<LeaguePeriod> current = Kinds.Select(kind => LeaguePeriod.Of(kind, DailyDay.Of(now)));
            IEnumerable<LeaguePeriod> open = record.HasSeenAPeriodClose
                ? current.SelectMany(period => new[] { period.Previous(), period }).Where(period => now < period.FinalAt)
                : current;
            return open.Where(period => player.Daily.HasCountedDayIn(period) && !record.GroupIn(period).HasValue);
        }

        /// <summary>
        /// Counts the player's arrival in one part of the period's join count, under Cloud Save's write lock, since Cloud Save
        /// has no atomic add, and gives the group the arrival falls in (Q188, Q189). Each try reads every part, adds one to
        /// the part chosen and writes it; when another call wrote that part first, the call waits a little and tries
        /// another part (Q185).
        /// </summary>
        private async Task<LeagueGroup> JoinAsync(LeaguePeriod period)
        {
            PartNumber part = _spread.FirstPart();
            for (int pass = 1; pass <= JoinWriteAttempts; pass++)
            {
                if (pass > 1)
                {
                    int conflicts = pass - 1;
                    await Task.Delay(_spread.PauseAfter(conflicts), _clock);
                    part = _spread.PartAfter(part);
                }

                JoinParts parts = await _store.JoinPartsAsync(period);
                JoinPart changed = parts[part].Value.WithOneMore();
                if (await _store.TryWriteJoinPartAsync(period, part, parts[part], changed))
                {
                    return LeagueGroup.Of(period, parts.ArrivalWith(part, changed));
                }
            }

            throw new InvalidOperationException("Other calls wrote the parts of the period's join count before every write.");
        }

        /// <summary>
        /// The period's table: not started when the player is in no group of it; otherwise their group's standings, their own
        /// entry written first when the group's copy differs from what their daily record gives.
        /// </summary>
        private async Task<LeagueTableAnswer> TableAsync(Settled settled, LeaguePeriod period, DailyDay today)
        {
            if (!settled.Record.GroupIn(period).TryGet(out LeagueGroup? group))
            {
                return LeagueTableAnswer.NotStarted();
            }

            LeagueEntry own = settled.EntryIn(period);
            IReadOnlyList<LeagueMember> members = await _store.MembersAsync(group);
            bool isKept = members.Any(member => member.Key == _player && member.Entry == own);
            if (!isKept)
            {
                await _store.WriteEntryAsync(group, _player, own);
            }

            IEnumerable<LeagueMember> others = members.Where(member => member.Key != _player);
            return LeagueTableAnswer.Standings(period.Key, today.DaysUntil(period.Next), RowsOf(others, new LeagueMember(_player, own)));
        }

        /// <summary>The player's entry in the period's group kept equal to what their daily record gives, reading that entry alone.</summary>
        private async Task KeepOwnEntryAsync(Settled settled, LeaguePeriod period)
        {
            if (!settled.Record.GroupIn(period).TryGet(out LeagueGroup? group))
            {
                return;
            }

            LeagueEntry own = settled.EntryIn(period);
            bool isKept = (await _store.EntryAsync(group, _player)).TryGet(out LeagueEntry? stored) && stored == own;
            if (!isKept)
            {
                await _store.WriteEntryAsync(group, _player, own);
            }
        }

        /// <summary>
        /// A group's rows: from the most points down, equal points in the order of their names, then of their keys, so that
        /// every call shows one order; each row at the place its points give (Q187), the player's own marked.
        /// </summary>
        private static IReadOnlyList<LeagueRowAnswer> RowsOf(IEnumerable<LeagueMember> others, LeagueMember own)
        {
            List<Row> rows = others.Select(member => new Row(member, false))
                .Append(new Row(own, true))
                .OrderByDescending(row => row.Member.Entry.Points.Value)
                .ThenBy(row => row.Member.Entry.Badge.Name.First)
                .ThenBy(row => row.Member.Entry.Badge.Name.Second)
                .ThenBy(row => row.Member.Key, StringComparer.Ordinal)
                .ToList();
            IReadOnlyList<LeaguePlace> places = LeagueRules.PlacesOf(rows.Select(row => row.Member.Entry.Points).ToList());
            return rows.Select((row, index) => LeagueRowAnswer.Of(row.Member.Entry, places[index], row.IsYou)).ToList();
        }

        /// <summary>A member's row before its place: the member, and whether they are the player.</summary>
        private sealed record Row(LeagueMember Member, bool IsYou);

        /// <summary>The player as this call settled them: their record as written, their daily record, and the results the answer shows.</summary>
        private sealed record Settled(LeagueRecord Record, PlayerDaily Daily, IReadOnlyList<LeagueResult> Shown)
        {
            /// <summary>The player's entry in the period, with their points there by their daily record.</summary>
            public LeagueEntry EntryIn(LeaguePeriod period) => Record.EntryIn(period, Daily.PointsIn(period));
        }
    }
}
