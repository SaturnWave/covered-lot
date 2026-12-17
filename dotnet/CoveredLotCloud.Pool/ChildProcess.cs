using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace CoveredLotCloud.Pool
{
    /// <summary>What a program that ran wrote, and how it ended.</summary>
    public sealed record ProcessOutput(int ExitCode, string StandardOutput, string StandardError);

    /// <summary>Runs another program to its end: the UGS tool and the engine's command-line tool.</summary>
    public static class ChildProcess
    {
        /// <summary>
        /// Runs the program with the arguments, each passed as one argument whatever it holds, and no input. Throws
        /// <see cref="PoolException"/> when the program does not start.
        /// </summary>
        public static ProcessOutput Run(string program, IEnumerable<string> arguments)
        {
            var start = new ProcessStartInfo(program)
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            foreach (string argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            Process? started;
            try
            {
                started = Process.Start(start);
            }
            catch (Win32Exception notStarted)
            {
                throw new PoolException("The program " + program + " did not start.", notStarted);
            }

            using Process process = started ?? throw new PoolException("The program " + program + " did not start.");
            process.StandardInput.Close();
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            return new ProcessOutput(process.ExitCode, output.GetAwaiter().GetResult(), error.GetAwaiter().GetResult());
        }
    }
}
