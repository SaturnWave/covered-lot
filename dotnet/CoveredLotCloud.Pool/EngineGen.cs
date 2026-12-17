using System.Globalization;
using System.IO;

namespace CoveredLotCloud.Pool
{
    /// <summary>The engine's generator, run through its command-line tool: <c>gen &lt;packId&gt; &lt;count&gt; [outDir] [--plan &lt;plan.json&gt;]</c>.</summary>
    public static class EngineGen
    {
        /// <summary>The file in the run's folder that gen's own output goes to: it names the run's pack, so it is never shown.</summary>
        public const string OutputFile = "gen-output.txt";

        /// <summary>
        /// Has gen make the given number of boards for the run's pack, by the plan, into the run's folder. Gen exits 1 when it
        /// rejected a slot, whose board it then leaves out; the boards it made are still good. Throws
        /// <see cref="PoolException"/> on any other failure.
        /// </summary>
        public static void Generate(PoolOptions options, PoolRun run, int count)
        {
            ProcessOutput output = ChildProcess.Run(
                "dotnet",
                new[] { options.EngineCli, "gen", run.Pack.Value, count.ToString(CultureInfo.InvariantCulture), run.Folder, "--plan", options.Plan });
            File.WriteAllText(Path.Combine(run.Folder, OutputFile), output.StandardOutput + output.StandardError);
            if (output.ExitCode != 0 && output.ExitCode != 1)
            {
                throw new PoolException(
                    "The engine's gen ended with exit code " + output.ExitCode.ToString(CultureInfo.InvariantCulture) + "; its output is in "
                    + Path.Combine(run.Folder, OutputFile) + ".");
            }
        }
    }
}
