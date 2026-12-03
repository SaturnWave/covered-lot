using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using PuzzleCore;
using PuzzleCore.Play;
using SharedClient.Analytics;

namespace CoveredLot.Core.Development
{
    /// <summary>One position of the timing run: timed, or one whose record did not end in a fail. Closed set.</summary>
    public abstract class FailTimingRow
    {
        private FailTimingRow(string id) => Id = id;

        public string Id { get; }

        /// <summary>A position timed: the fail screen's two solves, then the cause, and the collections during both.</summary>
        public sealed class Timed : FailTimingRow
        {
            public Timed(string id, long screenMicroseconds, long causeMicroseconds, int collections, NearMiss nearMiss, RewindReach reach, FailCause cause)
                : base(id)
            {
                ScreenMicroseconds = screenMicroseconds;
                CauseMicroseconds = causeMicroseconds;
                Collections = collections;
                NearMiss = nearMiss;
                Reach = reach;
                Cause = cause;
            }

            public long ScreenMicroseconds { get; }

            public long CauseMicroseconds { get; }

            public int Collections { get; }

            public NearMiss NearMiss { get; }

            public RewindReach Reach { get; }

            public FailCause Cause { get; }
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
    /// The timing run's rows and what they add up to: the fail screen's times (its two solves) and the screen's with the
    /// cause after it, each at its 50th, 95th and 99th percentile (nearest rank) and its longest, in milliseconds with one
    /// decimal, rounded down; the garbage collections; and the positions that did not fail. P13 needs the screen's 95th
    /// percentile at 250 ms at most on the reference phone (Q45). Integers only, as Core holds no floating point.
    /// </summary>
    public sealed class FailTimingReport
    {
        public FailTimingReport(ReadOnlyArray<FailTimingRow> rows) => Rows = rows;

        public ReadOnlyArray<FailTimingRow> Rows { get; }

        public IReadOnlyList<FailTimingRow.Timed> Timed => Rows.OfType<FailTimingRow.Timed>().ToList();

        public int NotFailed => Rows.Count(row => row is FailTimingRow.NotFailed);

        /// <summary>The log line: the counts, the percentiles of the screen and of the screen with the cause, and the collections.</summary>
        public string Line
        {
            get
            {
                IReadOnlyList<FailTimingRow.Timed> timed = Timed;
                List<long> screen = timed.Select(row => row.ScreenMicroseconds).ToList();
                List<long> withCause = timed.Select(row => row.ScreenMicroseconds + row.CauseMicroseconds).ToList();
                return new StringBuilder("fail timing: ")
                    .Append(Count(timed.Count)).Append(" positions timed, ").Append(Count(NotFailed)).Append(" not failed; screen ")
                    .Append(Percentiles(screen)).Append("; with the cause ").Append(Percentiles(withCause)).Append("; ")
                    .Append(Count(timed.Sum(row => row.Collections))).Append(" garbage collections")
                    .ToString();
            }
        }

        /// <summary>
        /// The rows as CSV, a header and one line each, ending with LF: id, screen_us, cause_us, collections, near_miss,
        /// rewind_reach, fail_cause (the analytics schema's words), or "not failed" for a row that was not timed.
        /// </summary>
        public string Csv
        {
            get
            {
                var text = new StringBuilder("id,screen_us,cause_us,collections,near_miss,rewind_reach,fail_cause\n");
                foreach (FailTimingRow row in Rows)
                {
                    text.Append(row.Id).Append(',');
                    if (row is FailTimingRow.Timed timed)
                    {
                        text.Append(Count(timed.ScreenMicroseconds)).Append(',').Append(Count(timed.CauseMicroseconds)).Append(',')
                            .Append(Count(timed.Collections)).Append(',').Append(EventWords.Of(timed.NearMiss)).Append(',')
                            .Append(EventWords.Of(timed.Reach)).Append(',').Append(EventWords.Of(timed.Cause));
                    }
                    else
                    {
                        text.Append(",,,not failed,,");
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

        /// <summary>Microseconds as milliseconds with one decimal, rounded down: "12.3 ms".</summary>
        public static string Milliseconds(long microseconds) =>
            Count(microseconds / 1000) + "." + Count(microseconds % 1000 / 100) + " ms";

        private static string Percentiles(IReadOnlyList<long> values) =>
            "p50 " + Milliseconds(Percentile(values, 50)) + ", p95 " + Milliseconds(Percentile(values, 95))
            + ", p99 " + Milliseconds(Percentile(values, 99)) + ", max " + Milliseconds(values.Count == 0 ? 0 : values.Max());

        private static string Count(long value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
