using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Records;
using PuzzleCore.Rules;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// One of the engine's golden records, which <see cref="EngineSmoke"/> replays on the device (P11; the shared design's
    /// golden replays). tools/sync-engine.sh stages them, unchanged, in Assets/Generated/Resources/Golden. The files carry
    /// no verdict, so each record here lists the verdict the engine's golden replay tests pin for it, and the number of
    /// events and the final state that the engine's replay command gives for it at the synced commit. Every record plays
    /// the Example, the brief's covered 6x6 board. Closed: the engine pins these three.
    /// </summary>
    public sealed class GoldenRecord
    {
        private const string ResourcesFolder = "Golden/";
        private const string RecordSuffix = ".pc-record";
        private const string JsonExtension = ".json";

        private GoldenRecord(string name, ReplayVerdict verdict, int events, ExactKey final)
        {
            Name = name;
            Verdict = verdict;
            Events = events;
            Final = final;
        }

        /// <summary>The brief's winning line, nine exits with no rescue.</summary>
        public static GoldenRecord Win { get; } = new GoldenRecord(
            "six-by-six-win",
            new ReplayVerdict.Valid(new Outcome.Won(), new MoveCount(9), SpareUsed: false),
            events: 15,
            final: WonState());

        /// <summary>A fail, a rewind of two moves that stops at the last cover lifted, and a win.</summary>
        public static GoldenRecord Rescue { get; } = new GoldenRecord(
            "six-by-six-rescue",
            new ReplayVerdict.Valid(new Outcome.Won(), new MoveCount(9), SpareUsed: false),
            events: 19,
            final: WonState());

        /// <summary>The rescue from before the reveal fence (P1): its rewind goes past a cover lifted, so the fifth action is refused.</summary>
        public static GoldenRecord RewindAcrossReveal { get; } = new GoldenRecord(
            "six-by-six-rewind-across-reveal",
            new ReplayVerdict.Invalid(new ActionIndex(4), InvalidReason.RewindOutOfRange),
            events: 6,
            final: new ExactKey(0x13e6a3b90b11a2d6UL, 0x436c574f9239799aUL));

        /// <summary>The three records, in the order the smoke test replays them.</summary>
        public static ReadOnlyArray<GoldenRecord> All { get; } = ReadOnlyArray.Of(Win, Rescue, RewindAcrossReveal);

        /// <summary>The record's name: its file name in the engine's packs/jam/golden, without ".pc-record.json".</summary>
        public string Name { get; }

        /// <summary>The verdict the replay gives.</summary>
        public ReplayVerdict Verdict { get; }

        /// <summary>How many events the replay reports, up to the end of the record or the action it refuses.</summary>
        public int Events { get; }

        /// <summary>The exact state the replay ends in.</summary>
        public ExactKey Final { get; }

        /// <summary>The path Resources.Load takes for the record: the Golden folder and its file name, without ".json".</summary>
        public string ResourcesPath => ResourcesFolder + Name + RecordSuffix;

        /// <summary>The record's file name in Assets/Generated/Resources/Golden, as the engine names it.</summary>
        public string FileName => Name + RecordSuffix + JsonExtension;

        /// <summary>The won state both valid records end in: every vehicle gone and every bay empty.</summary>
        private static ExactKey WonState() => new ExactKey(0x6cf70ba6bc5ff853UL, 0x107035c6c85e2801UL);
    }
}
