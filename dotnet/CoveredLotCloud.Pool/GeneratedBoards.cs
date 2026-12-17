using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using PuzzleCore;
using PuzzleCore.Packs;
using PuzzleCore.Randomness;
using PuzzleCore.Records;

namespace CoveredLotCloud.Pool
{
    /// <summary>
    /// The boards the engine's gen wrote for a pack, read back and checked: its presentation file,
    /// <c>{packId}.presentation.json</c>, lists the levels it made in slot order, each with its fingerprint and grades, and
    /// each level's canonical text is in <c>{levelId}.pc-lot</c> (the engine's LotPackFiles names). A slot gen rejected
    /// is not listed. Each board must be its level's canonical text, with the fingerprint the presentation gives and a par.
    /// </summary>
    public static class GeneratedBoards
    {
        /// <summary>The pack's boards in slot order. Throws <see cref="PoolException"/> naming the first board that fails a check, by its slot.</summary>
        public static IReadOnlyList<DailyBoard> Read(string folder, PackId pack)
        {
            PresentationFile presentation = PresentationJson.Read(TextOf(folder, pack.Value + ".presentation.json")) switch
            {
                PresentationReadResult.Read read => read.File,
                PresentationReadResult.UnsupportedVersion => throw new PoolException("The engine wrote a presentation file of a version this tool does not read."),
                PresentationReadResult.Invalid => throw new PoolException("The engine's presentation file does not read."),
                var other => throw new UnknownEngineCaseException(other),
            };
            if (presentation.Game != GameKind.Jam || presentation.Pack != pack)
            {
                throw new PoolException("The engine's presentation file is not of the run's Jam pack.");
            }

            var boards = new List<DailyBoard>();
            foreach (PresentationLevel level in presentation.Levels)
            {
                boards.Add(BoardOf(folder, level));
            }

            return boards;
        }

        private static DailyBoard BoardOf(string folder, PresentationLevel level)
        {
            string slot = "slot " + level.Slot.Value.ToString(CultureInfo.InvariantCulture);
            if (!level.Grade.Plan.PeakPar.TryGet(out CapacityCount peakPar))
            {
                throw new PoolException("The board of " + slot + " has no par in the presentation file.");
            }

            DailyBoard board;
            try
            {
                board = DailyBoard.Of(TextOf(folder, level.Level.Value + ".pc-lot"), new PeakPar(peakPar));
            }
            catch (FormatException broken)
            {
                throw new PoolException("The board of " + slot + " does not read: " + broken.Message, broken);
            }

            if (!board.Fingerprint.Equals(level.Fingerprint))
            {
                throw new PoolException("The board of " + slot + " is not the level the presentation file names.");
            }

            return board;
        }

        private static string TextOf(string folder, string fileName)
        {
            try
            {
                return File.ReadAllText(Path.Combine(folder, fileName));
            }
            catch (IOException unread)
            {
                throw new PoolException("A file the engine's gen should have written does not read.", unread);
            }
            catch (UnauthorizedAccessException refused)
            {
                throw new PoolException("A file the engine's gen should have written may not be read.", refused);
            }
        }
    }
}
