using System;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLotCloud
{
    /// <summary>
    /// The Daily Lot's server side for one player's call (Q182, docs/daily-lot-server.md). GetDaily serves today's board
    /// from the hidden pool and opens the player's counted attempt of the day; SubmitDaily judges that attempt's record and
    /// counts it. Today is the server's UTC day (E1), and each player has one counted attempt a day (Q9), which their record
    /// holds under Cloud Save's write lock.
    /// The day's figures count an opened attempt before the player's record says opened, and a result after the record
    /// says counted. A call that fails between its two writes therefore leaves the figures one opened attempt over, or one
    /// result short, and never with more results than opened attempts. A failed call is no answer; the phone asks again.
    /// </summary>
    public sealed class DailyLot
    {
        /// <summary>How many times the player's record is written when another call of the player keeps changing it between read and write.</summary>
        public const int PlayerWriteAttempts = 3;

        /// <summary>
        /// How many times the day's figures are written when other calls keep changing them between read and write. Every
        /// player of the day writes the one key; piece 3's bots measure how often they meet.
        /// </summary>
        public const int FiguresWriteAttempts = 10;

        private readonly IDailyStore _store;
        private readonly TimeProvider _clock;

        public DailyLot(IDailyStore store, TimeProvider clock)
        {
            _store = store;
            _clock = clock;
        }

        /// <summary>GetDaily: today's board and the player's counted attempt, which their first call of the day opens.</summary>
        public async Task<GetDailyAnswer> OpenAsync()
        {
            DailyDay today = DailyDay.Today(_clock);
            if (!(await _store.BoardAsync(today)).TryGet(out DailyBoard? board))
            {
                return GetDailyAnswer.NoBoard();
            }

            return await AttemptOpenedOnAsync(today) switch
            {
                DailyAttempt.Opened => GetDailyAnswer.Open(today, board),
                DailyAttempt.Counted counted => GetDailyAnswer.Counted(today, board, counted.Result, (await _store.FiguresAsync(today)).Value),
                var other => throw new InvalidOperationException("Not a state of a counted attempt: " + other + "."),
            };
        }

        /// <summary>
        /// SubmitDaily: judges the record by the checks in <see cref="DailyRefusal"/>'s order, the first that fails being the
        /// answer, and counts a record that passes them all, first in the player's record, then in the day's figures.
        /// </summary>
        public async Task<SubmitDailyAnswer> SubmitAsync(string recordJson) =>
            DailyClaim.Of(recordJson, DailyDay.Today(_clock)) switch
            {
                DailyClaim.Refused refused => SubmitDailyAnswer.Refused(refused.Reason),
                DailyClaim.OnDay claim => await CountAsync(recordJson, claim),
                var other => throw new InvalidOperationException("Not a claim of a daily record: " + other + "."),
            };

        /// <summary>
        /// The player's counted attempt of the day, opened now when they had none: the day's figures count one more opened
        /// attempt first, then the player's record says opened. When another call of the player opens it between this call's
        /// read and write, the attempt is that call's, and the figures may count it twice.
        /// </summary>
        private async Task<DailyAttempt> AttemptOpenedOnAsync(DailyDay day)
        {
            bool openingCounted = false;
            for (int pass = 1; pass <= PlayerWriteAttempts; pass++)
            {
                Stored<PlayerDaily> player = await _store.PlayerAsync();
                if (player.Value.On(day).TryGet(out DailyAttempt? attempt))
                {
                    return attempt;
                }

                if (!openingCounted)
                {
                    await ChangeFiguresAsync(day, figures => figures.WithOneMoreOpened());
                    openingCounted = true;
                }

                if (await _store.TryWritePlayerAsync(player, player.Value.Opening(day)))
                {
                    return new DailyAttempt.Opened();
                }
            }

            throw new InvalidOperationException("Another call changed the player's daily record before every write.");
        }

        /// <summary>
        /// The checks a claim on today or yesterday still meets, then the count. The board must be the pool's for the day
        /// with the record's fingerprint, the player's attempt open, and the replay finished. The replay runs once, before
        /// the player's record is read, but its refusals come after that record's.
        /// </summary>
        private async Task<SubmitDailyAnswer> CountAsync(string recordJson, DailyClaim.OnDay claim)
        {
            LevelRef level = claim.Record.Level;
            if (!(await _store.BoardAsync(claim.Day)).TryGet(out DailyBoard? board) || board.Fingerprint.Hex != level.Fingerprint.Hex)
            {
                return SubmitDailyAnswer.Refused(DailyRefusal.UnknownBoard);
            }

            DailyJudgement judgement = DailyJudgement.Of(recordJson, level, board);
            for (int pass = 1; pass <= PlayerWriteAttempts; pass++)
            {
                Stored<PlayerDaily> player = await _store.PlayerAsync();
                if (RefusalBy(player.Value, claim.Day).TryGet(out DailyRefusal refusal))
                {
                    return SubmitDailyAnswer.Refused(refusal);
                }

                switch (judgement)
                {
                    case DailyJudgement.Refused refused:
                        return SubmitDailyAnswer.Refused(refused.Reason);
                    case DailyJudgement.Finished finished:
                        if (await _store.TryWritePlayerAsync(player, player.Value.Counting(claim.Day, finished.Result)))
                        {
                            DailyFigures figures = await ChangeFiguresAsync(claim.Day, current => current.With(finished.Result));
                            return SubmitDailyAnswer.Counted(finished.Result, figures);
                        }

                        break;
                    default:
                        throw new InvalidOperationException("Not a judgement of a replay: " + judgement + ".");
                }
            }

            throw new InvalidOperationException("Another call changed the player's daily record before every write.");
        }

        /// <summary>The refusal the player's record gives a record of the day: not opened, or counted already. None when the attempt is open.</summary>
        private static Option<DailyRefusal> RefusalBy(PlayerDaily player, DailyDay day)
        {
            if (!player.On(day).TryGet(out DailyAttempt? attempt))
            {
                return Option.Some(DailyRefusal.NotOpened);
            }

            return attempt is DailyAttempt.Counted ? Option.Some(DailyRefusal.AlreadyCounted) : Option.None<DailyRefusal>();
        }

        /// <summary>
        /// Writes the change into the day's figures under Cloud Save's write lock, reading them again and redoing the change
        /// when another call wrote them first, since Cloud Save has no atomic add. Answers the figures written.
        /// </summary>
        private async Task<DailyFigures> ChangeFiguresAsync(DailyDay day, Func<DailyFigures, DailyFigures> change)
        {
            for (int pass = 1; pass <= FiguresWriteAttempts; pass++)
            {
                Stored<DailyFigures> figures = await _store.FiguresAsync(day);
                DailyFigures changed = change(figures.Value);
                if (await _store.TryWriteFiguresAsync(day, figures, changed))
                {
                    return changed;
                }
            }

            throw new InvalidOperationException("Other calls changed the day's figures before every write.");
        }
    }
}
