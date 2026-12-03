using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using PuzzleCore;
using PuzzleCore.Play;
using SharedClient.Analytics;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// One timing of a position's fail: the fail screen's two solves, then the cause, each in whole microseconds, the
    /// garbage collections in each window, and what the analysis found.
    /// </summary>
    public sealed class FailMeasure
    {
        public FailMeasure(long screenMicroseconds, long causeMicroseconds, int screenCollections, int causeCollections, NearMiss nearMiss, RewindReach reach, FailCause cause)
        {
            ScreenMicroseconds = screenMicroseconds;
            CauseMicroseconds = causeMicroseconds;
            ScreenCollections = screenCollections;
            CauseCollections = causeCollections;
            NearMiss = nearMiss;
            Reach = reach;
            Cause = cause;
        }

        public long ScreenMicroseconds { get; }

        public long CauseMicroseconds { get; }

        public int ScreenCollections { get; }

        public int CauseCollections { get; }

        public NearMiss NearMiss { get; }

        public RewindReach Reach { get; }

        public FailCause Cause { get; }
    }

    /// <summary>One position of the timing run: timed, or one whose record did not end in a fail. Closed set.</summary>
    public abstract class FailTimingRow
    {
        private FailTimingRow(string id) => Id = id;

        public string Id { get; }

        /// <summary>A position timed twice: in the cold pass and in the warm one.</summary>
        public sealed class Timed : FailTimingRow
        {
            public Timed(string id, FailMeasure cold, FailMeasure warm)
                : base(id)
            {
                Cold = cold;
                Warm = warm;
            }

            public FailMeasure Cold { get; }

            public FailMeasure Warm { get; }
        }

        /// <summary>A position whose record did not end in a fail, or held an action the run does not replay.</summary>
        public sealed class NotFailed : FailTimingRow
        {
            public NotFailed(string id)
                : base(id)
            {
            }
        }
    }

    /// <summary>
    /// The timing run's rows and what they add up to, for the cold pass and the warm one apart: the fail screen's times
    /// (its two solves) and the screen's with the cause after it, each at its 50th, 95th and 99th percentile (nearest
    /// rank) and its longest, in milliseconds with one decimal, rounded up, so a time over a line never reads as under it;
    /// the garbage collections in the screens' windows and in the causes'; and the positions that did not fail. P13 needs
    /// the screen's 95th percentile at 250 ms at most on the reference phone (Q45). Integers only, as Core holds no
    /// floating point.
    /// </summary>
    public sealed class FailTimingReport
    {
        public FailTimingReport(ReadOnlyArray<FailTimingRow> rows) => Rows = rows;

        public ReadOnlyArray<FailTimingRow> Rows { get; }

        public IReadOnlyList<FailTimingRow.Timed> Timed => Rows.OfType<FailTimingRow.Timed>().ToList();

        public int NotFailed => Rows.Count(row => row is FailTimingRow.NotFailed);

        /// <summary>The log line: the counts, then for each pass the percentiles of the screen and of the screen with the cause, and its collections.</summary>
        public string Line
        {
            get
            {
                IReadOnlyList<FailTimingRow.Timed> timed = Timed;
                return new StringBuilder("fail timing: ")
                    .Append(Count(timed.Count)).Append(" positions timed, ").Append(Count(NotFailed)).Append(" not failed; cold ")
                    .Append(Pass(timed.Select(row => row.Cold).ToList())).Append("; warm ")
                    .Append(Pass(timed.Select(row => row.Warm).ToList()))
                    .ToString();
            }
        }

        /// <summary>
        /// The rows as CSV, a header and one line each, ending with LF: the id; for the cold pass and then the warm one, the
        /// screen's and the cause's microseconds and collections; and the warm pass's near_miss, rewind_reach and fail_cause
        /// (the analytics schema's words); or "not failed" in place of the times for a row that was not timed.
        /// </summary>
        public string Csv
        {
            get
            {
                var text = new StringBuilder(
                    "id,cold_screen_us,cold_cause_us,cold_screen_gc,cold_cause_gc,warm_screen_us,warm_cause_us,warm_screen_gc,warm_cause_gc,near_miss,rewind_reach,fail_cause\n");
                foreach (FailTimingRow row in Rows)
                {
                    text.Append(row.Id).Append(',');
                    if (row is FailTimingRow.Timed timed)
                    {
                        AppendMeasure(text, timed.Cold);
                        AppendMeasure(text, timed.Warm);
                        text.Append(EventWords.Of(timed.Warm.NearMiss)).Append(',').Append(EventWords.Of(timed.Warm.Reach)).Append(',')
                            .Append(EventWords.Of(timed.Warm.Cause));
                    }
                    else
                    {
                        text.Append("not failed,,,,,,,,,,");
                    }

                    text.Append('\n');
                }

                return text.ToString();
            }
        }

        /// <summary>The value at the percentile's nearest rank of the values sorted; 0 for none.</summary>
        public static long Percentile(IReadOnlyList<long> values, int percent)
        {
            if (values.Count == 0)
            {
                return 0;
            }

            List<long> sorted = values.OrderBy(value => value).ToList();
            int rank = ((percent * sorted.Count) + 99) / 100;
            return sorted[System.Math.Max(0, rank - 1)];
        }

        /// <summary>Microseconds as milliseconds with one decimal, rounded up: "12.4 ms" for 12,345 µs.</summary>
        public static string Milliseconds(long microseconds)
        {
            long tenths = (microseconds + 99) / 100;
            return Count(tenths / 10) + "." + Count(tenths % 10) + " ms";
        }

        private static void AppendMeasure(StringBuilder text, FailMeasure measure) =>
            text.Append(Count(measure.ScreenMicroseconds)).Append(',').Append(Count(measure.CauseMicroseconds)).Append(',')
                .Append(Count(measure.ScreenCollections)).Append(',').Append(Count(measure.CauseCollections)).Append(',');

        private static string Pass(IReadOnlyList<FailMeasure> measures) =>
            "screen " + Percentiles(measures.Select(measure => measure.ScreenMicroseconds).ToList())
            + "; with the cause " + Percentiles(measures.Select(measure => measure.ScreenMicroseconds + measure.CauseMicroseconds).ToList())
            + "; " + Count(measures.Sum(measure => measure.ScreenCollections)) + " garbage collections in the screens, "
            + Count(measures.Sum(measure => measure.CauseCollections)) + " in the causes";

        private static string Percentiles(IReadOnlyList<long> values) =>
            "p50 " + Milliseconds(Percentile(values, 50)) + ", p95 " + Milliseconds(Percentile(values, 95))
            + ", p99 " + Milliseconds(Percentile(values, 99)) + ", max " + Milliseconds(values.Count == 0 ? 0 : values.Max());

        private static string Count(long value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
