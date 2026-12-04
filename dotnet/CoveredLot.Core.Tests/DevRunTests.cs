using CoveredLot.Core.Development;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// How a launch names a development run: "par-paths" is the par-path replay, "captures" the design's captures and
    /// "fail-timings" P13's timing run, under the key "covered-lot-run"; any other name, a different case, a stray space or
    /// an empty name is none. On a command
    /// line the run is the argument after the first "-covered-lot-run": none when nothing follows it, when it is missing or
    /// when it names no run.
    /// </summary>
    public sealed class DevRunTests
    {
        [Fact]
        public void The_name_par_paths_is_the_par_path_replay_under_the_key_covered_lot_run()
        {
            Assert.Equal("covered-lot-run", DevRuns.Key);
            Assert.Equal(Option.Some(DevRun.ParPaths), DevRuns.Named("par-paths"));
        }

        [Fact]
        public void The_name_captures_is_the_design_s_captures_run_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.Captures), DevRuns.Named("captures"));
            Assert.Equal(Option.Some(DevRun.Captures), DevRuns.OnCommandLine(new[] { "Unity.exe", "-batchmode", "-covered-lot-run", "captures", "-logFile", "captures.log" }));
        }

        [Fact]
        public void The_name_fail_timings_is_P13_s_timing_run_on_a_launch_and_on_a_command_line()
        {
            Assert.Equal(Option.Some(DevRun.FailTimings), DevRuns.Named("fail-timings"));
            Assert.Equal(Option.Some(DevRun.FailTimings), DevRuns.OnCommandLine(new[] { "Unity.exe", "-covered-lot-run", "fail-timings" }));
        }

        [Theory]
        [InlineData("")]
        [InlineData("Par-Paths")]
        [InlineData("par-paths ")]
        [InlineData("par_paths")]
        [InlineData("Captures")]
        [InlineData("capture")]
        [InlineData("fail-screens")]
        [InlineData("fail-timing")]
        [InlineData("Fail-Timings")]
        [InlineData("fail_timings")]
        public void Any_other_name_is_no_run(string name)
        {
            Assert.Equal(Option.None<DevRun>(), DevRuns.Named(name));
        }

        [Fact]
        public void On_a_command_line_the_run_is_the_argument_after_the_first_flag()
        {
            Assert.Equal(Option.Some(DevRun.ParPaths), DevRuns.OnCommandLine(new[] { "Covered Lot.exe", "-covered-lot-run", "par-paths" }));
            Assert.Equal(Option.Some(DevRun.ParPaths), DevRuns.OnCommandLine(new[] { "-batchmode", "-covered-lot-run", "par-paths", "-covered-lot-run", "other" }));
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(new[] { "-covered-lot-run", "other", "-covered-lot-run", "par-paths" }));
        }

        [Fact]
        public void A_command_line_with_no_name_after_the_flag_or_no_flag_names_no_run()
        {
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(new[] { "Covered Lot.exe", "-covered-lot-run" }));
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(new[] { "Covered Lot.exe", "par-paths" }));
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(System.Array.Empty<string>()));
            Assert.Equal(Option.None<DevRun>(), DevRuns.OnCommandLine(new[] { "-Covered-Lot-Run", "par-paths" }));
        }
    }
}
