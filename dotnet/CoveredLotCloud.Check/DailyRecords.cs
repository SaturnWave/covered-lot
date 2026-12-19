using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The records the live check's Daily Lot steps send (docs/daily-lot-server.md section 4), made from the board GetDaily
    /// served, as the phone makes a counted attempt's record: the board won along its par path in DailyProof mode, and
    /// copies the module must refuse. Those are the win in Campaign mode, the win naming a fingerprint one digit away from the
    /// board's, the win naming tomorrow's level, the win naming the level of the day before yesterday, the par path cut short
    /// of its last exit, and the path's first exit followed by a spare, a booster DailyProof refuses. Each action is stamped
    /// 0 ms after the one before. The .NET tests judge each record with the module's own code.
    /// </summary>
    public sealed class DailyRecords
    {
        private static readonly ElapsedMs NoTime = new(0);

        private DailyRecords(
            DailyResult win, string won, string inCampaign, string changedFingerprint, string forTomorrow, string tooOld, string cutShort, string withASpare)
        {
            Win = win;
            Won = won;
            InCampaign = inCampaign;
            ChangedFingerprint = changedFingerprint;
            ForTomorrow = forTomorrow;
            TooOld = tooOld;
            CutShort = cutShort;
            WithASpare = withASpare;
        }

        /// <summary>The won record's result: won, at a peak of the board's par, with that par.</summary>
        public DailyResult Win { get; }

        /// <summary>The board won along its par path, in DailyProof mode.</summary>
        public string Won { get; }

        /// <summary>The win in Campaign mode.</summary>
        public string InCampaign { get; }

        /// <summary>The win, naming the board's level with a fingerprint one digit away from its own.</summary>
        public string ChangedFingerprint { get; }

        /// <summary>The win, naming tomorrow's level with the board's fingerprint.</summary>
        public string ForTomorrow { get; }

        /// <summary>The win, naming the level of the day before yesterday with the board's fingerprint.</summary>
        public string TooOld { get; }

        /// <summary>The par path without its last exit: every action replays, and the attempt is not finished.</summary>
        public string CutShort { get; }

        /// <summary>The par path's first exit, then a spare.</summary>
        public string WithASpare { get; }

        /// <summary>
        /// The records of the served board. Throws <see cref="CheckBrokeOffException"/> when the board is no level the
        /// module loads, or when its par path does not peak at the board's par: those are the pool's mistakes.
        /// </summary>
        public static DailyRecords Of(ServedBoard board)
        {
            ReadOnlyArray<Exit> path = SolvedParPath(Loaded(board)).Path;
            if (path.Count < 2)
            {
                throw new CheckBrokeOffException("Today's board's par path has fewer than two exits.");
            }

            DailyDay day = DayOf(board);
            List<RecordAction<Exit>> moves = path.Select(Move).ToList();
            LevelRef changed = board.Level with { Fingerprint = Fingerprints.OneDigitChanged(board.Level.Fingerprint) };
            return new DailyRecords(
                win: new DailyResult(DailyEnd.Won, new Peak(board.Par.Bays), board.Par),
                won: Write(board.Level, PlayMode.DailyProof, moves),
                inCampaign: Write(board.Level, PlayMode.Campaign, moves),
                changedFingerprint: Write(changed, PlayMode.DailyProof, moves),
                forTomorrow: Write(LevelOn(day.Plus(1), board), PlayMode.DailyProof, moves),
                tooOld: Write(LevelOn(day.Plus(-2), board), PlayMode.DailyProof, moves),
                cutShort: Write(board.Level, PlayMode.DailyProof, moves.Take(moves.Count - 1)),
                withASpare: Write(board.Level, PlayMode.DailyProof, new[] { moves[0], new RecordAction<Exit>.TakeSpare(NoTime) }));
        }

        /// <summary>The record of the moves on the served board in DailyProof mode, as the phone sends a counted attempt.</summary>
        public static string Played(ServedBoard board, IEnumerable<Exit> moves) => Write(board.Level, PlayMode.DailyProof, moves.Select(Move));

        /// <summary>
        /// The served board as the module loads it from the pool. Throws <see cref="CheckBrokeOffException"/> when its text
        /// is not a level's canonical text.
        /// </summary>
        public static PoolBoard Loaded(ServedBoard board)
        {
            try
            {
                return PoolBoard.Of(board.Text, board.Par);
            }
            catch (FormatException notALevel)
            {
                throw new CheckBrokeOffException("Today's board is not a level's canonical text, as the module loads one.", notALevel);
            }
        }

        /// <summary>
        /// The board's par path, as the engine's peak-par search finds it. Throws <see cref="CheckBrokeOffException"/> when
        /// the search finds none, or one that does not peak at the board's par.
        /// </summary>
        public static PeakParResult.Found SolvedParPath(PoolBoard board) =>
            LotSolver.PeakPar(board.Level, board.Level.Bays.AsCapacity, LotBudgets.PeakPar) switch
            {
                PeakParResult.Found found when found.Peak.Value == board.Par.Bays.Value => found,
                PeakParResult.Found found => throw new CheckBrokeOffException(
                    "The served board's par path peaks at " + found.Peak.Value.ToString(CultureInfo.InvariantCulture)
                    + " bays, but the pool gives it a par of " + board.Par.Bays.Value.ToString(CultureInfo.InvariantCulture) + "."),
                _ => throw new CheckBrokeOffException("The peak-par search finds no path through the served board."),
            };

        /// <summary>The UTC day of the served board, whose key Core's reader has checked.</summary>
        public static DailyDay DayOf(ServedBoard board) =>
            DailyDay.Parse(board.Day).TryGet(out DailyDay day)
                ? day
                : throw new InvalidOperationException("Core's reader served a board whose day is no day's key.");

        /// <summary>The level of the day's pack, named with the served board's fingerprint.</summary>
        private static LevelRef LevelOn(DailyDay day, ServedBoard board) =>
            DailyLevel.PackOf(day.Key).TryGet(out PackId pack) && DailyLevel.LevelOf(pack).TryGet(out LevelId level)
                ? new LevelRef(pack, level, board.Level.Fingerprint)
                : throw new InvalidOperationException("A day's key names no daily level.");

        private static RecordAction<Exit> Move(Exit exit) => new RecordAction<Exit>.Move(exit, NoTime);

        private static string Write(LevelRef level, PlayMode mode, IEnumerable<RecordAction<Exit>> actions) =>
            RecordJson.Write(new ActionRecord<Exit>(GameKind.Jam, mode, level, LotText.RulesVersion, ReadOnlyArray.CopyOf(actions)), ExitJson.Instance);
    }
}
