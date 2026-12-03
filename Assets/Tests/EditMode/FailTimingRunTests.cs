using System;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Core.Development;
using CoveredLot.Tests.Support;
using NUnit.Framework;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// P13's timing run in Unity's runtime (non-design item 15): it reads the staged positions from Resources, with the
    /// shipped forms' level texts, times every one of the 232, none of which fails to fail, and writes a CSV row for each
    /// into the folder given, under a header. The times are the editor's, not the phone's: the reference phone gives P13's.
    /// </summary>
    [HostileCulture]
    public sealed class FailTimingRunTests
    {
        private string _folder = string.Empty;

        [SetUp]
        public void MakeAFolderOfItsOwn()
        {
            _folder = Path.Combine(Path.GetTempPath(), "covered-lot-fail-timing-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void DeleteTheFolder()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [Test]
        public void The_run_times_every_staged_position_and_writes_a_row_for_each()
        {
            FailTimingReport report = FailTimingRun.Run(_folder).TryGet(out FailTimingReport? run) ? run : throw new AssertionException("The run did not read its positions.");
            string[] lines = File.ReadAllText(Path.Combine(_folder, FailTimingRun.CsvName)).Split('\n');

            Assert.That(report.Timed.Count, Is.EqualTo(232), "the positions timed");
            Assert.That(report.NotFailed, Is.EqualTo(0), "the positions that did not fail");
            Assert.That(lines.Length, Is.EqualTo(234), "the CSV's lines: a header, a row for each position, and the empty part after the last LF");
            Assert.That(report.Line, Does.StartWith("fail timing: 232 positions timed, 0 not failed; cold screen p50 "), "the summary");
        }
    }
}
