using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// EngineSmokeTest's replay (P11): the engine's golden records replayed through the engine the game ships, on whatever
    /// runs it, each compared with the verdict the engine's golden replay tests pin and the number of events and final
    /// state the engine's replay command gives (<see cref="GoldenRecord"/>). The
    /// editor's EditMode test runs it on Unity's Mono, and a development build runs it once at start on the phone, under
    /// IL2CPP, so a difference between the runtimes shows before any level is played. It reads the Example, the board
    /// every golden record plays, through the level host, and the records through the golden host.
    /// </summary>
    public static class EngineSmoke
    {
        private const string GoldenPack = "golden-jam";
        private const string GoldenLevel = "six-by-six";

        /// <summary>One check for each golden record, in the order of <see cref="GoldenRecord.All"/>.</summary>
        public static ReadOnlyArray<EngineSmokeCheck> Run(ILevelTexts levels, IGoldenTexts goldens)
        {
            Option<Example> example = LoadExample(levels);
            var checks = new List<EngineSmokeCheck>(GoldenRecord.All.Count);
            foreach (GoldenRecord record in GoldenRecord.All)
            {
                Option<SmokeFailure> failure = example.TryGet(out Example? board)
                    ? Replayed(record, board, goldens.Read(record))
                    : Option.Some(SmokeFailure.ExampleNotLoaded);
                checks.Add(new EngineSmokeCheck(record, failure));
            }

            return ReadOnlyArray.CopyOf(checks);
        }

        /// <summary>Whether every check passed: each golden record replayed as the engine pins it.</summary>
        public static bool AllPassed(ReadOnlyArray<EngineSmokeCheck> checks)
        {
            foreach (EngineSmokeCheck check in checks)
            {
                if (!check.Passed)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Compares a replay's report with what the engine pins for the record: the verdict first, then the number of
        /// events, then the final state. None when all three are the pinned ones.
        /// </summary>
        public static Option<SmokeFailure> Compare(GoldenRecord record, ReplayReport report)
        {
            if (!record.Verdict.Equals(report.Verdict))
            {
                return Option.Some(SmokeFailure.VerdictDiffers);
            }

            if (record.Events != report.Events.Count)
            {
                return Option.Some(SmokeFailure.EventsDiffer);
            }

            return record.Final == report.Final ? Option.None<SmokeFailure>() : Option.Some(SmokeFailure.FinalStateDiffers);
        }

        private static Option<SmokeFailure> Replayed(GoldenRecord record, Example example, Option<string> text)
        {
            if (!text.TryGet(out string? json))
            {
                return Option.Some(SmokeFailure.RecordMissing);
            }

            if (!(RecordJson.Read(json, ExitJson.Instance) is RecordReadResult<Exit>.Read read))
            {
                return Option.Some(SmokeFailure.RecordUnreadable);
            }

            if (!read.Record.Level.Equals(example.Reference))
            {
                return Option.Some(SmokeFailure.OtherLevel);
            }

            var rules = new JamRules(example.Level);
            return Compare(record, Replay.Run(rules, rules.Start, read.Record.Mode, read.Record.Actions));
        }

        /// <summary>
        /// The Example as the engine reads and loads it, with the reference a golden record names it by: the golden pack's
        /// and the board's ids as the engine parses them, and the fingerprint of the Example's text. None when any of
        /// them fails, so the failure shows as the Example's.
        /// </summary>
        private static Option<Example> LoadExample(ILevelTexts levels)
        {
            if (!levels.Read(new LevelTextName.Example()).TryGet(out string? text)
                || !(LotText.Read(text) is LotTextResult.Read read)
                || !(LotLoader.Load(read.Definition) is LoadResult.Loaded loaded)
                || !PackId.Parse(GoldenPack).TryGet(out PackId pack)
                || !LevelId.Parse(GoldenLevel).TryGet(out LevelId level))
            {
                return Option.None<Example>();
            }

            return Option.Some(new Example(loaded.Level, new LevelRef(pack, level, LevelFingerprint.OfText(text))));
        }

        /// <summary>The Example's level and the reference of its pack, level id and text, which the golden records name.</summary>
        private sealed class Example
        {
            public Example(LotLevel level, LevelRef reference)
            {
                Level = level;
                Reference = reference;
            }

            public LotLevel Level { get; }

            public LevelRef Reference { get; }
        }
    }
}
