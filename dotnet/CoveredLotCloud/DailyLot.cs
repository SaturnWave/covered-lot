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
    /// The figures are kept in parts (Q185, <see cref="FiguresParts"/>): a call adds to one part, so that the day's players
    /// seldom write the same stored value at once, and answers the parts added up.
    /// </summary>
    public sealed class DailyLot
    {
        /// <summary>How many times the player's record is written when another call of the player keeps changing it between read and write.</summary>
        public const int PlayerWriteAttempts = 3;

        /// <summary>
        /// How many times a call tries to write a part of the day's figures when other calls keep writing the part it chose
        /// between its read and its write. After each such conflict it waits a little and tries another part (Q185).
        /// </summary>
        public const int FiguresWriteAttempts = 10;

        private readonly IDailyStore _store;
        private readonly TimeProvider _clock;
        private readonly IPartSpread _spread;

        public DailyLot(IDailyStore store, TimeProvider clock, IPartSpread spread)
        {
            _store = store;
            _clock = clock;
            _spread = spread;
        }

        /// <summary>GetDaily: today's board and the player's counted attempt, which their first call of the day opens.</summary>
        public async Task<GetDailyAnswer> OpenAsync()
        {
            DailyDay today = DailyDay.Today(_clock);
            if (!(await _store.BoardAsync(today)).TryGet(out PoolBoard? board))
            {
                return GetDailyAnswer.NoBoard();
            }

            return await AttemptOpenedOnAsync(today) switch
            {
                DailyAttempt.Opened => GetDailyAnswer.Open(today, board),
                DailyAttempt.Counted counted => GetDailyAnswer.Counted(today, board, counted.Result, (await _store.FiguresAsync(today)).Figures),
                var other => throw new InvalidOperationException("Not a state of a counted attempt: " + other + "."),
            };
        }

        /// <summary>
        /// GetDaily for a phone that knows its player's attempt to be counted and asks how the day stands now. It opens nothing:
        /// when the day has turned over since, so that the player has no counted attempt today, the answer holds no board.
        /// </summary>
        public async Task<GetDailyAnswer> LookAsync()
        {
            DailyDay today = DailyDay.Today(_clock);
            Stored<PlayerDaily> player = await _store.PlayerAsync();
            if (!player.Value.On(today).TryGet(out DailyAttempt? attempt) || !(attempt is DailyAttempt.Counted counted)
                || !(await _store.BoardAsync(today)).TryGet(out PoolBoard? board))
            {
                return GetDailyAnswer.NoBoard();
            }

            return GetDailyAnswer.Counted(today, board, counted.Result, (await _store.FiguresAsync(today)).Figures);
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
                    await ChangeFiguresAsync(day, (parts, part) => parts.OpeningIn(part));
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
            if (!(await _store.BoardAsync(claim.Day)).TryGet(out PoolBoard? board) || board.Fingerprint.Hex != level.Fingerprint.Hex)
            {
                return SubmitDailyAnswer.Refused(DailyRefusal.UnknownBoard);
            }

            AttemptJudgement judgement = AttemptJudgement.Of(recordJson, level, board);
            for (int pass = 1; pass <= PlayerWriteAttempts; pass++)
            {
                Stored<PlayerDaily> player = await _store.PlayerAsync();
                if (RefusalBy(player.Value, claim.Day).TryGet(out DailyRefusal refusal))
                {
                    return SubmitDailyAnswer.Refused(refusal);
                }

                switch (judgement)
                {
                    case AttemptJudgement.Refused refused:
                        return SubmitDailyAnswer.Refused(RefusalOf(refused.Fault));
                    case AttemptJudgement.Finished finished:
                        if (await _store.TryWritePlayerAsync(player, player.Value.Counting(claim.Day, finished.Result)))
                        {
                            DailyFigures figures = await ChangeFiguresAsync(claim.Day, (parts, part) => parts.CountingIn(part, finished.Result));
                            return SubmitDailyAnswer.Counted(finished.Result, figures);
                        }

                        break;
                    default:
                        throw new InvalidOperationException("Not a judgement of a replay: " + judgement + ".");
                }
            }

            throw new InvalidOperationException("Another call changed the player's daily record before every write.");
        }

        /// <summary>The daily's refusal for the replay's fault.</summary>
        private static DailyRefusal RefusalOf(AttemptFault fault) => fault switch
        {
            AttemptFault.InvalidReplay => DailyRefusal.InvalidReplay,
            AttemptFault.NotFinished => DailyRefusal.NotFinished,
            _ => throw new ArgumentOutOfRangeException(nameof(fault), fault, "Not a fault of a replay."),
        };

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
        /// Writes the change into one part of the day's figures under Cloud Save's write lock, since Cloud Save has no atomic
        /// add. Each try reads every part, changes the part chosen and writes it; when another call wrote that part first,
        /// the call waits a little and tries another part (Q185). Answers the day's figures as written: the parts read, with
        /// the changed part in place of the one read.
        /// </summary>
        private async Task<DailyFigures> ChangeFiguresAsync(DailyDay day, Func<FiguresParts, PartNumber, FiguresPart> change)
        {
            PartNumber part = _spread.FirstPart();
            for (int pass = 1; pass <= FiguresWriteAttempts; pass++)
            {
                if (pass > 1)
                {
                    int conflicts = pass - 1;
                    await Task.Delay(_spread.PauseAfter(conflicts), _clock);
                    part = _spread.PartAfter(part);
                }

                FiguresParts parts = await _store.FiguresAsync(day);
                FiguresPart changed = change(parts, part);
                if (await _store.TryWriteFiguresPartAsync(day, part, parts[part], changed))
                {
                    return parts.FiguresWith(part, changed);
                }
            }

            throw new InvalidOperationException("Other calls wrote the parts of the day's figures before every write.");
        }
    }
}
