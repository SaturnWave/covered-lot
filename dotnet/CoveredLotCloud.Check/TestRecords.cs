using System;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;

namespace CoveredLotCloud.Check
{
    /// <summary>
    /// The records the live check sends, made offline through the game's own Core from the level texts the module holds:
    /// form A's Level 1 played tap by tap in a GameSession along its par path, as a player wins it, and four records the
    /// server must refuse: the level lost along a losing order, the par path cut short of its last exit, the win renamed to
    /// a level id no form lists, and the win with one digit of the level's fingerprint changed. The .NET tests judge each
    /// with the module's own check first.
    /// </summary>
    public sealed class TestRecords
    {
        /// <summary>A slot of the pack that no form lists, so its level id names no level the module holds.</summary>
        private static readonly LevelIndex UnlistedSlot = new(9999);

        /// <summary>
        /// Vehicles of form A's Level 1 that fill its five bays when they leave in this order, so the attempt is lost; the
        /// session tests lose the level the same way.
        /// </summary>
        private static readonly byte[] LosingOrder = { 0, 5, 6, 8, 3 };

        private TestRecords(LevelRef level, string won, string lost, string cutShort, string unlistedLevel, string changedFingerprint)
        {
            Level = level;
            Won = won;
            Lost = lost;
            CutShort = cutShort;
            UnlistedLevel = unlistedLevel;
            ChangedFingerprint = changedFingerprint;
        }

        /// <summary>The level the records play: form A's Level 1.</summary>
        public LevelRef Level { get; }

        /// <summary>Level 1 won along its par path.</summary>
        public string Won { get; }

        /// <summary>Level 1 lost along its losing order: every action replays, and the attempt ends failed.</summary>
        public string Lost { get; }

        /// <summary>The par path without its last exit: every action replays, and the level is not won.</summary>
        public string CutShort { get; }

        /// <summary>The win, naming a level id of the same pack that no form lists.</summary>
        public string UnlistedLevel { get; }

        /// <summary>The win, naming Level 1 with a fingerprint one digit away from its own.</summary>
        public string ChangedFingerprint { get; }

        /// <summary>The records of form A's Level 1. Throws when the texts do not give its level or the search finds no par path.</summary>
        public static TestRecords OfLevelOne(ILevelTexts texts)
        {
            CatalogueEntry levelOne = LevelOne(texts);
            ReadOnlyArray<Exit> path = ParPath(levelOne);
            ActionRecord<Exit> won = Played(levelOne, path);
            ActionRecord<Exit> cutShort = Played(levelOne, ReadOnlyArray.CopyOf(path.Take(path.Count - 1)));
            return new TestRecords(
                level: won.Level,
                won: Write(won),
                lost: Write(LostAttempt(levelOne)),
                cutShort: Write(cutShort),
                unlistedLevel: Write(Unlisted(won)),
                changedFingerprint: Write(Refingerprinted(won)));
        }

        private static CatalogueEntry LevelOne(ILevelTexts texts) =>
            LevelCatalogue.Load(texts, TestForm.A) is CatalogueResult.Ready ready && ready.Entries.Count > 1
                ? ready.Entries[1]
                : throw new InvalidOperationException("Form A's levels do not load from the module's texts.");

        private static ReadOnlyArray<Exit> ParPath(CatalogueEntry entry) =>
            LotSolver.PeakPar(entry.Level, entry.Level.Bays.AsCapacity, LotBudgets.PeakPar) is PeakParResult.Found found
                ? found.Path
                : throw new InvalidOperationException("The peak-par search finds no path through Level 1.");

        /// <summary>The record of a new session after a tap on each exit's vehicle, in order.</summary>
        private static ActionRecord<Exit> Played(CatalogueEntry entry, ReadOnlyArray<Exit> path)
        {
            var session = new GameSession(entry);
            foreach (Exit exit in path)
            {
                _ = session.Tap(exit.Piece);
            }

            return RecordOf(session);
        }

        /// <summary>The record of a new session after a tap on each vehicle of <see cref="LosingOrder"/>; throws unless it is lost.</summary>
        private static ActionRecord<Exit> LostAttempt(CatalogueEntry entry)
        {
            var session = new GameSession(entry);
            foreach (byte piece in LosingOrder)
            {
                _ = session.Tap(new PieceId(piece));
            }

            return session.Outcome is Outcome.Failed
                ? RecordOf(session)
                : throw new InvalidOperationException("Level 1's losing order does not lose it.");
        }

        private static ActionRecord<Exit> RecordOf(GameSession session) =>
            session.Record.TryGet(out ActionRecord<Exit>? record)
                ? record
                : throw new InvalidOperationException("A listed level's session makes no record.");

        private static ActionRecord<Exit> Unlisted(ActionRecord<Exit> record) =>
            LevelId.For(record.Level.Pack, UnlistedSlot).TryGet(out LevelId unlisted)
                ? record with { Level = record.Level with { Level = unlisted } }
                : throw new InvalidOperationException("The pack's slot 9999 has no level id.");

        private static ActionRecord<Exit> Refingerprinted(ActionRecord<Exit> record)
        {
            string hex = record.Level.Fingerprint.Hex;
            string changed = string.Concat(hex[0] == '0' ? "1" : "0", hex.AsSpan(1));
            return LevelFingerprint.Parse(changed).TryGet(out LevelFingerprint fingerprint)
                ? record with { Level = record.Level with { Fingerprint = fingerprint } }
                : throw new InvalidOperationException("A fingerprint with one digit changed does not parse.");
        }

        private static string Write(ActionRecord<Exit> record) => RecordJson.Write(record, ExitJson.Instance);
    }
}
