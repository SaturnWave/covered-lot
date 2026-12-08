using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Play;
using PuzzleCore.Search;
using SharedClient.Analytics;

namespace CoveredLot.Core
{
    /// <summary>
    /// The debug overlay's lines (P12 item 10; CoveredLot.md's debug overlay), which only development builds show, over a
    /// level in play, above the development line. The user's design shows no overlay, so these are plain lines built as the
    /// development line is, their parts joined by " | ", with the analytics schema's words for the engine's answers
    /// (EventWords), as the log writes them (Q128).
    /// </summary>
    public static partial class Copy
    {
        /// <summary>
        /// The overlay's lines over the level in play. First the level's: its grade (none for the Example), its PeakPar and
        /// its slack, the bays it has beyond its PeakPar: "plan | move par 14 | dead end 31.2% | spare need 1 | min free 2 |
        /// peak par 4 | slack 1", "think D2 | ..." for a Think level, "no grade | peak par 3 | slack 1" for the Example. With
        /// the reading of a fail, two lines more: the near miss and the rewind reach, then the fail cause, each as the
        /// game's analysis works it out, with the solves it ran and the nodes they visited: "near miss yes, 3 to win
        /// (solves 1, nodes 812) | rewind reach winnable (solves 1, nodes 2410)" and "fail cause capacity, losing move 2
        /// back (solves 4, nodes 9312)".
        /// </summary>
        public static ReadOnlyArray<string> DevOverlay(CatalogueEntry entry, Option<FailReading> fail)
        {
            var lines = new List<string> { DevLevelLine(entry) };
            if (fail.TryGet(out FailReading? reading))
            {
                lines.Add("near miss " + NearMissWords(reading.NearMiss.Answer) + CostWords(reading.NearMiss.Cost) + DevLineSeparator
                    + "rewind reach " + EventWords.Of(reading.RewindReach.Answer) + CostWords(reading.RewindReach.Cost));
                lines.Add("fail cause " + CauseWords(reading.Cause.Answer) + CostWords(reading.Cause.Cost));
            }

            return ReadOnlyArray.CopyOf(lines);
        }

        /// <summary>The overlay's line for the level: its grade, then its PeakPar and its slack.</summary>
        private static string DevLevelLine(CatalogueEntry entry)
        {
            var parts = new List<string>();
            if (entry.Listing.TryGet(out LevelListing? listing))
            {
                LevelGrade grade = listing.Grade;
                parts.Add(grade.Deduction.TryGet(out DeductionGrade.Graded? deduction)
                    ? EventWords.Of(grade.Kind) + " " + RungWord(deduction.Rung)
                    : EventWords.Of(grade.Kind));
                parts.Add("move par " + Number(grade.Plan.Par.Value));
                parts.Add("dead end " + Percent(grade.Plan.DeadEnd));
                parts.Add("spare need " + Number(grade.Plan.SpareNeed.Value));
                parts.Add("min free " + Number(grade.Plan.MinFreeCapacity.Value));
            }
            else
            {
                parts.Add("no grade");
            }

            int peakPar = entry.PeakPar.Bays.Value;
            parts.Add("peak par " + Number(peakPar));
            parts.Add("slack " + Number(entry.Level.Bays.Value - peakPar));
            return string.Join(DevLineSeparator, parts);
        }

        /// <summary>A deduction rung as the grades name it: "D1", "D2", "D3".</summary>
        private static string RungWord(DeductionRung rung) => rung switch
        {
            DeductionRung.D1 => "D1",
            DeductionRung.D2 => "D2",
            DeductionRung.D3 => "D3",
            _ => throw new UnknownEngineCaseException(rung),
        };

        /// <summary>Per mille as a percent with its one decimal: 312 reads "31.2%".</summary>
        private static string Percent(PerMille share) => Number(share.Value / 10) + "." + Number(share.Value % 10) + "%";

        /// <summary>The near miss in the schema's word, a yes with the moves its solve needed to the win: "yes, 3 to win".</summary>
        private static string NearMissWords(NearMiss nearMiss) =>
            nearMiss is NearMiss.Yes yes ? EventWords.Of(nearMiss) + ", " + Number(yes.MovesFromWin.Value) + " to win" : EventWords.Of(nearMiss);

        /// <summary>The fail cause in the schema's word, with how far back the losing move was: "capacity, losing move 2 back".</summary>
        private static string CauseWords(FailCause cause) => cause switch
        {
            FailCause.Capacity capacity => EventWords.Of(cause) + LosingMoveWords(capacity.LosingMoveBack),
            FailCause.Deduction deduction => EventWords.Of(cause) + LosingMoveWords(deduction.LosingMoveBack),
            FailCause.Unknown => EventWords.Of(cause),
            _ => throw new UnknownEngineCaseException(cause),
        };

        private static string LosingMoveWords(MoveCount back) => ", losing move " + Number(back.Value) + " back";

        /// <summary>What a part of the analysis cost: " (solves 4, nodes 9312)".</summary>
        private static string CostWords(SolveCost cost) => " (solves " + Number(cost.Solves) + ", nodes " + Number(cost.Nodes.Value) + ")";
    }
}
