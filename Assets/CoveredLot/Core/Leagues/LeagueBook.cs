using System.Collections.Generic;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Leagues
{
    /// <summary>
    /// What the phone keeps of the player's league: whether they play in it, the tables as the server last gave them, the
    /// results they have not been shown yet, and a sign the server has not kept yet. The server gives a result once, so the
    /// phone keeps it until the player has seen it. Immutable; the desk turns it over (<see cref="LeagueDesk"/>), and
    /// <see cref="LeagueBookJson"/> writes it.
    /// </summary>
    public sealed class LeagueBook
    {
        internal LeagueBook(
            LeagueMembership membership,
            Option<LeagueTable.Standings> week,
            Option<LeagueTable.Standings> month,
            ReadOnlyArray<LeagueResult> results,
            Option<SignToSend> signToSend)
        {
            Membership = membership;
            Week = week;
            Month = month;
            Results = results;
            SignToSend = signToSend;
        }

        /// <summary>A player's who has not been told of the league.</summary>
        public static LeagueBook Empty { get; } = EmptyOf(LeagueMembership.NotAsked);

        public LeagueMembership Membership { get; }

        /// <summary>The last table of a week the server gave, which may be over by now; None before the first.</summary>
        public Option<LeagueTable.Standings> Week { get; }

        /// <summary>The last table of a month the server gave, which may be over by now; None before the first.</summary>
        public Option<LeagueTable.Standings> Month { get; }

        /// <summary>The results the player has not been shown yet, at most one of each kind of league: the week's first.</summary>
        public ReadOnlyArray<LeagueResult> Results { get; }

        /// <summary>A sign the player has chosen and the server has not kept yet; None when none waits.</summary>
        public Option<SignToSend> SignToSend { get; }

        /// <summary>The kept table of the period; None when the server gave none of it.</summary>
        public Option<LeagueTable.Standings> TableOf(LeagueSpan span)
        {
            Option<LeagueTable.Standings> kept = span.Kind == LeagueKind.Monthly ? Month : Week;
            return kept.TryGet(out LeagueTable.Standings? table) && table.Period == span.Key ? kept : Option.None<LeagueTable.Standings>();
        }

        /// <summary>The book of a player who is in the league from now on.</summary>
        internal LeagueBook WithPlayerIn() => new(LeagueMembership.In, Week, Month, Results, SignToSend);

        /// <summary>The book of a player who stays out from now on, which holds nothing of the league any more.</summary>
        internal static LeagueBook WithPlayerOut(LeagueMembership leavingOrOut) => EmptyOf(leavingOrOut);

        /// <summary>
        /// This book once the servers hold nothing of the player any more. One who was in is told how the league works and asked
        /// again, before the server hears of them anew; one who stays out stays out, with nobody left to tell.
        /// </summary>
        internal LeagueBook WithNothingOnline() =>
            Membership is LeagueMembership.In or LeagueMembership.NotAsked ? Empty : EmptyOf(LeagueMembership.Out);

        /// <summary>
        /// This book with the server's answer: its tables in place of the kept ones, and its results beside the ones the
        /// player has not seen. A sign the server has not kept yet stands in the new tables all the same.
        /// </summary>
        internal LeagueBook With(LeagueAnswer answer)
        {
            Option<LeagueTable.Standings> month = answer.Month.TryGet(out LeagueTable? given) ? StandingsOf(given) : Month;
            var book = new LeagueBook(Membership, StandingsOf(answer.Week), month, NewestOfEachKind(Results, answer.Results), SignToSend);
            return SignToSend.TryGet(out SignToSend? waiting) ? book.WithOwnSign(waiting.Sign) : book;
        }

        /// <summary>This book with the sign beside the player's own name, still to be sent to the server.</summary>
        internal LeagueBook WithSignToSend(SignToSend chosen) =>
            new LeagueBook(Membership, Week, Month, Results, Option.Some(chosen)).WithOwnSign(chosen.Sign);

        internal LeagueBook WithSignSent() => new(Membership, Week, Month, Results, Option.None<SignToSend>());

        internal LeagueBook WithoutResult(LeagueResult shown)
        {
            var left = new List<LeagueResult>();
            foreach (LeagueResult result in Results)
            {
                if (!ReferenceEquals(result, shown))
                {
                    left.Add(result);
                }
            }

            return new(Membership, Week, Month, ReadOnlyArray.CopyOf(left), SignToSend);
        }

        private static LeagueBook EmptyOf(LeagueMembership membership) => new(
            membership,
            Option.None<LeagueTable.Standings>(),
            Option.None<LeagueTable.Standings>(),
            ReadOnlyArray.Empty<LeagueResult>(),
            Option.None<SignToSend>());

        private LeagueBook WithOwnSign(Option<PlayerSign> sign) => new(Membership, WithOwnSign(Week, sign), WithOwnSign(Month, sign), Results, SignToSend);

        private static Option<LeagueTable.Standings> WithOwnSign(Option<LeagueTable.Standings> kept, Option<PlayerSign> sign)
        {
            if (!kept.TryGet(out LeagueTable.Standings? table))
            {
                return kept;
            }

            var rows = new List<LeagueRow>(table.Rows.Count);
            foreach (LeagueRow row in table.Rows)
            {
                rows.Add(row.IsYou ? new LeagueRow(new PlayerBadge(row.Badge.Name, sign), row.Tag, row.Points, row.Place, isYou: true) : row);
            }

            return Option.Some(new LeagueTable.Standings(table.Period, table.DaysLeft, ReadOnlyArray.CopyOf(rows)));
        }

        /// <summary>The table's standings; None for a period the player has not started.</summary>
        private static Option<LeagueTable.Standings> StandingsOf(LeagueTable table) =>
            table is LeagueTable.Standings standings ? Option.Some(standings) : Option.None<LeagueTable.Standings>();

        /// <summary>
        /// The newest result of each kind of league, the week's first. The server gives them oldest first, and a player who
        /// has not looked for weeks is shown the last one, not all of them.
        /// </summary>
        private static ReadOnlyArray<LeagueResult> NewestOfEachKind(ReadOnlyArray<LeagueResult> before, ReadOnlyArray<LeagueResult> given)
        {
            var newest = new List<LeagueResult>();
            foreach (LeagueKind kind in new[] { LeagueKind.Weekly, LeagueKind.Monthly })
            {
                LeagueResult? last = LastOf(kind, given) ?? LastOf(kind, before);
                if (last != null)
                {
                    newest.Add(last);
                }
            }

            return ReadOnlyArray.CopyOf(newest);
        }

        private static LeagueResult? LastOf(LeagueKind kind, ReadOnlyArray<LeagueResult> results)
        {
            LeagueResult? last = null;
            foreach (LeagueResult result in results)
            {
                last = result.Kind == kind ? result : last;
            }

            return last;
        }
    }
}
