using System;
using CoveredLot.Core;
using CoveredLot.Core.Development;
using PuzzleCore;
using PuzzleCore.Json;
using UnityEngine;

namespace CoveredLot.Client
{
    /// <summary>
    /// P13's timing run on the device (non-design item 15; <see cref="FailTiming"/>): it reads the fail positions from
    /// Resources (FailTiming/fail-positions, with the shipped forms' level texts), times the fail screen's solves and the
    /// cause on each with the device's steady clock (Stopwatch) and counts the garbage collections, writes the rows to
    /// fail-timing.csv in the folder given (Application.persistentDataPath in the game, for adb to pull) and logs the
    /// summary: an error when a position did not fail or fewer than 200 were timed. A development build runs it at a launch
    /// that names fail-timings (DevRun.FailTimings, through GameRoot), and the EditMode tests run it in the editor.
    /// </summary>
    public static class FailTimingRun
    {
        /// <summary>The positions' text in Resources, without its extension.</summary>
        public const string PositionsResource = "FailTiming/fail-positions";

        public const string CsvName = "fail-timing.csv";

        /// <summary>The fewest positions the run must time (non-design item 15): fewer is logged as an error.</summary>
        public const int LeastPositions = 200;

        /// <summary>The report of the run; None when the positions did not read, which is logged as an error.</summary>
        public static Option<FailTimingReport> Run(string folder)
        {
            Debug.Log("FailTimingRun: timing the staged fail positions.");
            TextAsset? asset = Resources.Load<TextAsset>(PositionsResource);
            if (asset == null)
            {
                Debug.LogError("FailTimingRun: Resources holds no " + PositionsResource + ".");
                return Option.None<FailTimingReport>();
            }

            string text = asset.text;
            Resources.UnloadAsset(asset);
            FileLoadResult<ReadOnlyArray<FailPosition>> read = FailPositions.Read(text, new ResourcesLevelTexts());
            ReadOnlyArray<FailPosition> positions;
            switch (read)
            {
                case FileLoadResult<ReadOnlyArray<FailPosition>>.Loaded loaded:
                    positions = loaded.Value;
                    break;
                case FileLoadResult<ReadOnlyArray<FailPosition>>.Invalid invalid:
                    FileProblem first = invalid.Problems[0];
                    Debug.LogError("FailTimingRun: the positions do not read: " + first.Path + ": " + first.Message);
                    return Option.None<FailTimingReport>();
                default:
                    throw new UnknownEngineCaseException(read);
            }

            FailTimingReport report = FailTiming.Run(positions, System.Diagnostics.Stopwatch.GetTimestamp, System.Diagnostics.Stopwatch.Frequency, () => GC.CollectionCount(0));
            _ = new KeptFile(folder, CsvName, "fail timing").Write(report.Csv);
            if (report.NotFailed == 0 && report.Timed.Count >= LeastPositions)
            {
                Debug.Log(report.Line);
            }
            else
            {
                Debug.LogError(report.Line);
            }

            return Option.Some(report);
        }
    }
}
