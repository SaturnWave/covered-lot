using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The records the live check's duel steps send (docs/duel-server.md section 12), made from the board StartDuel served,
    /// as the phone makes a duel attempt's record: the board won along its par path in Competitive mode, and the path's
    /// first exit followed by a concession; and copies the module must refuse. Those are the win in Campaign mode, the win
    /// naming a fingerprint one digit away from the board's, the win naming the level of a duel nobody plays, the par path
    /// cut short of its last exit, and the path's first exit followed by a spare, a booster Competitive mode refuses. Each
    /// action is stamped 0 ms after the one before.
    /// </summary>
    public sealed class DuelRecords
    {
        private static readonly ElapsedMs NoTime = new(0);

        /// <summary>The id of the duel whose level <see cref="OfNoDuel"/> names: one the module's random ids never give in practice.</summary>
        public const string NoDuelHex = "00000000000000000000000000000000";

        private DuelRecords(
            DailyResult win, string won, string conceded, string inCampaign, string changedFingerprint, string ofNoDuel, string cutShort, string withASpare)
        {
            Win = win;
            Won = won;
            Conceded = conceded;
            InCampaign = inCampaign;
            ChangedFingerprint = changedFingerprint;
            OfNoDuel = ofNoDuel;
            CutShort = cutShort;
            WithASpare = withASpare;
        }

        /// <summary>The won record's result: won, at a peak of the board's par, with that par.</summary>
        public DailyResult Win { get; }

        /// <summary>The board won along its par path, in Competitive mode.</summary>
        public string Won { get; }

        /// <summary>The par path's first exit, then a concession.</summary>
        public string Conceded { get; }

        /// <summary>The win in Campaign mode.</summary>
        public string InCampaign { get; }

        /// <summary>The win, naming the duel's level with a fingerprint one digit away from its board's.</summary>
        public string ChangedFingerprint { get; }

        /// <summary>The win, naming the level of the duel whose id is all zeros, with the board's fingerprint.</summary>
        public string OfNoDuel { get; }

        /// <summary>The par path without its last exit: every action replays, and the attempt is not finished.</summary>
        public string CutShort { get; }

        /// <summary>The par path's first exit, then a spare.</summary>
        public string WithASpare { get; }

        /// <summary>
        /// The records of the served board. Throws <see cref="CheckBrokeOffException"/> when the board is no level the
        /// module loads, or when its par path does not peak at the board's par: those are the pool's mistakes.
        /// </summary>
        public static DuelRecords Of(DuelBoard board)
        {
            ReadOnlyArray<Exit> path = DailyRecords.SolvedParPath(Loaded(board)).Path;
            if (path.Count < 2)
            {
                throw new CheckBrokeOffException("The duel's board's par path has fewer than two exits.");
            }

            List<RecordAction<Exit>> moves = path.Select(Move).ToList();
            LevelRef changed = board.Level with { Fingerprint = Fingerprints.OneDigitChanged(board.Level.Fingerprint) };
            DuelId noDuel = DuelId.Parse(NoDuelHex).TryGet(out DuelId? parsed) ? parsed : throw new InvalidOperationException("Zeros give no duel's id.");
            LevelRef ofNoDuel = new(DuelLevel.PackOf(noDuel), DuelLevel.LevelOf(noDuel), board.Level.Fingerprint);
            return new DuelRecords(
                win: new DailyResult(DailyEnd.Won, new Peak(board.Par.Bays), board.Par),
                won: Write(board.Level, PlayMode.Competitive, moves),
                conceded: Write(board.Level, PlayMode.Competitive, new[] { moves[0], new RecordAction<Exit>.Concede(NoTime) }),
                inCampaign: Write(board.Level, PlayMode.Campaign, moves),
                changedFingerprint: Write(changed, PlayMode.Competitive, moves),
                ofNoDuel: Write(ofNoDuel, PlayMode.Competitive, moves),
                cutShort: Write(board.Level, PlayMode.Competitive, moves.Take(moves.Count - 1)),
                withASpare: Write(board.Level, PlayMode.Competitive, new[] { moves[0], new RecordAction<Exit>.TakeSpare(NoTime) }));
        }

        /// <summary>The record of the moves on the served board in Competitive mode, as the phone sends a duel's attempt.</summary>
        public static string Played(DuelBoard board, IEnumerable<Exit> moves) => Write(board.Level, PlayMode.Competitive, moves.Select(Move));

        /// <summary>
        /// The served board as the module loads it from the pool. Throws <see cref="CheckBrokeOffException"/> when its text
        /// is not a level's canonical text.
        /// </summary>
        public static PoolBoard Loaded(DuelBoard board)
        {
            try
            {
                return PoolBoard.Of(board.Text, board.Par);
            }
            catch (FormatException notALevel)
            {
                throw new CheckBrokeOffException("The duel's board is not a level's canonical text, as the module loads one.", notALevel);
            }
        }

        private static RecordAction<Exit> Move(Exit exit) => new RecordAction<Exit>.Move(exit, NoTime);

        private static string Write(LevelRef level, PlayMode mode, IEnumerable<RecordAction<Exit>> actions) =>
            RecordJson.Write(new ActionRecord<Exit>(GameKind.Jam, mode, level, LotText.RulesVersion, ReadOnlyArray.CopyOf(actions)), ExitJson.Instance);
    }
}
